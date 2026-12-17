import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';
import { API_BASE_URL } from './config/api.config';
import { AuthResponse } from './services/auth.service';
import { SavedEvidenceItem } from './services/evidence-api.service';
import { EvidenceStateService } from './services/evidence-state.service';

describe('App', () => {
  const baseUrl = 'http://localhost:5239';
  let httpMock: HttpTestingController;
  let router: Router;

  const sampleSession: AuthResponse = {
    accessToken: 'jwt-token',
    accessTokenExpiresAtUtc: '2026-12-17T01:00:00Z',
    refreshToken: 'refresh-token',
    refreshTokenExpiresAtUtc: '2026-12-24T01:00:00Z',
    user: {
      id: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
      email: 'alice@example.com',
      displayName: 'Alice',
      roles: ['Consumer']
    }
  };

  const persistedItem: SavedEvidenceItem = {
    id: '22222222-2222-2222-2222-222222222222',
    ownerId: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
    evidenceId: 'EV-URG-001-0',
    ruleId: 'URG-001',
    category: 'Urgency pressure',
    severity: 'Medium',
    evidence: 'Hurry',
    context: 'Hurry',
    sourceStart: 0,
    sourceEnd: 5,
    explanation: 'Time-sensitive language.',
    recommendation: 'Verify deadline.',
    pageUrl: 'https://example.com/item',
    reviewStatus: 'Needs Review',
    savedAtUtc: '2026-12-17T00:00:00Z',
    rowVersion: 'AAAAAAAAAQE='
  };

  beforeEach(async () => {
    globalThis.localStorage?.clear();
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(routes),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    globalThis.localStorage?.clear();
  });

  function flushHealthOnly(): void {
    httpMock
      .expectOne(`${baseUrl}/api/health`)
      .flush({ status: 'online', database: 'connected', service: 'Nazarix.Api' });
  }

  it('should render overview headline on /overview and allow guest /scanner route', async () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    flushHealthOnly();

    await router.navigate(['/overview']);
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('See beyond.');

    await router.navigate(['/scanner']);
    fixture.detectChanges();
    expect(fixture.componentInstance.activeSection()).toBe('Smart Scanner');
  });

  it('should navigate to /price-simulator and redirect guests from /evidence to /login', async () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    flushHealthOnly();

    await router.navigate(['/price-simulator']);
    fixture.detectChanges();
    expect(fixture.componentInstance.activeSection()).toBe('True Price Simulator');

    await router.navigate(['/evidence']);
    fixture.detectChanges();
    expect(router.url).toContain('/login');
  });

  it('should render persisted evidence on /evidence and handle 409 conflict', async () => {
    globalThis.localStorage?.setItem('nazarix.auth.session', JSON.stringify(sampleSession));
    const evidenceState = TestBed.inject(EvidenceStateService);
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    flushHealthOnly();
    httpMock
      .expectOne(`${baseUrl}/api/evidence`)
      .flush({ totalRecords: 1, records: [persistedItem] });

    await router.navigate(['/evidence']);
    fixture.detectChanges();
    httpMock
      .expectOne(`${baseUrl}/api/evidence`)
      .flush({ totalRecords: 1, records: [persistedItem] });
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Urgency pressure');
    expect(compiled.textContent).toContain('Alice');

    evidenceState.updateReviewStatus(persistedItem, 'Reviewed');
    const patchReq = httpMock.expectOne(`${baseUrl}/api/evidence/${persistedItem.id}/review`);
    patchReq.flush(
      { detail: 'The evidence record was modified by another request.' },
      { status: 409, statusText: 'Conflict' }
    );
    expect(evidenceState.evidenceError()).toContain('modified by another request');
  });
});
