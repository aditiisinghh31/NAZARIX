import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { API_BASE_URL } from '../../config/api.config';
import { ConsumerGuardianComponent } from './consumer-guardian.component';

describe('ConsumerGuardianComponent', () => {
  const baseUrl = 'http://localhost:5239';
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    globalThis.localStorage?.clear();
    await TestBed.configureTestingModule({
      imports: [ConsumerGuardianComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should render guest guidance without fabricating alerts', () => {
    const fixture = TestBed.createComponent(ConsumerGuardianComponent);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Sign in to inspect your personal Consumer Guardian feed');
    expect(text).toContain('does not fabricate alerts');
  });

  it('should load alerts, recommendations, and filterable history for signed-in users', () => {
    globalThis.localStorage?.setItem(
      'nazarix.auth.session',
      JSON.stringify({
        accessToken: 'jwt-token',
        expiresAtUtc: '2099-01-01T00:00:00Z',
        refreshToken: 'refresh-token',
        refreshTokenExpiresAtUtc: '2099-01-08T00:00:00Z',
        user: {
          id: 'user-1',
          email: 'alice@example.com',
          displayName: 'Alice',
          roles: ['User']
        }
      })
    );

    const fixture = TestBed.createComponent(ConsumerGuardianComponent);
    const comp = fixture.componentInstance;
    fixture.detectChanges();

    const req = httpMock.expectOne(`${baseUrl}/api/v1/guardian/summary`);
    req.flush({
      riskPosture: 'Elevated Attention',
      totalSavedFindings: 2,
      needsReviewCount: 1,
      reviewedCount: 1,
      dismissedCount: 0,
      highSeverityCount: 1,
      mediumSeverityCount: 0,
      lowSeverityCount: 1,
      alerts: [
        {
          alertId: 'GRD-CHG-001',
          category: 'Hidden or additional charges',
          highestSeverity: 'High',
          totalCount: 1,
          needsReviewCount: 1,
          reviewedCount: 0,
          dismissedCount: 0,
          riskSummary: '1 unreviewed finding(s) require attention.',
          recommendedAction: 'Check complete checkout total.',
          latestObservedUtc: '2026-12-17T10:00:00Z'
        }
      ],
      recommendations: [
        {
          category: 'Hidden or additional charges',
          priority: 'High',
          action: 'Check complete checkout total.',
          relatedFindingsCount: 1
        }
      ],
      history: [
        {
          id: 'rec-1',
          ownerId: 'user-1',
          evidenceId: 'EV-1',
          ruleId: 'CHG-001',
          category: 'Hidden or additional charges',
          severity: 'High',
          evidence: 'convenience fee',
          context: 'A convenience fee applies.',
          sourceStart: 2,
          sourceEnd: 17,
          explanation: 'Hidden charge.',
          recommendation: 'Check complete checkout total.',
          pageUrl: 'https://shop.example.com/cart',
          reviewStatus: 'Needs Review',
          savedAtUtc: '2026-12-17T10:00:00Z',
          rowVersion: 'AAAAAAAAAQE='
        },
        {
          id: 'rec-2',
          ownerId: 'user-1',
          evidenceId: 'EV-2',
          ruleId: 'SOC-001',
          category: 'Social proof pressure',
          severity: 'Low',
          evidence: 'popular choice',
          context: 'Popular choice.',
          sourceStart: 0,
          sourceEnd: 14,
          explanation: 'Social nudge.',
          recommendation: 'Check reviews.',
          pageUrl: null,
          reviewStatus: 'Reviewed',
          savedAtUtc: '2026-12-17T09:00:00Z',
          rowVersion: 'AAAAAAAAAQI='
        }
      ],
      capabilities: [
        {
          capability: 'Real-time browser extension alerts & background price watch',
          available: false,
          detail: 'Not available on this host.'
        }
      ],
      disclaimer: 'Consumer Guardian reflects only your saved Evidence Studio records.'
    });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Elevated Attention');
    expect(text).toContain('Hidden or additional charges');
    expect(comp.filteredHistory().length).toBe(2);

    comp.severityFilter.set('High');
    expect(comp.filteredHistory().length).toBe(1);
    expect(comp.filteredHistory()[0].id).toBe('rec-1');
  });
});
