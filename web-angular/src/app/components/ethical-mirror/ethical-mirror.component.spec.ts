import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../../config/api.config';
import { EthicalMirrorComponent } from './ethical-mirror.component';

describe('EthicalMirrorComponent', () => {
  const baseUrl = 'http://localhost:5239';
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EthicalMirrorComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should load criteria and compute Decision Clarity Score via API', () => {
    const fixture = TestBed.createComponent(EthicalMirrorComponent);
    const comp = fixture.componentInstance;
    fixture.detectChanges();

    const criteriaReq = httpMock.expectOne(`${baseUrl}/api/v1/ethical-mirror/criteria`);
    criteriaReq.flush([
      {
        criterionId: 'PRICE-DISCLOSURE',
        label: 'Upfront Total Price Disclosure',
        description: 'All fees disclosed.',
        weight: 25
      }
    ]);
    fixture.detectChanges();

    comp.form.controls.merchantName.setValue('Northstar Retail');
    comp.form.controls.pageUrl.setValue('https://northstar.example.com/item');

    const statusSelect = (fixture.nativeElement as HTMLElement).querySelector('#status-0') as HTMLSelectElement;
    statusSelect.value = 'Observed';
    statusSelect.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    comp.assess();

    const assessReq = httpMock.expectOne(`${baseUrl}/api/v1/ethical-mirror/assess`);
    expect(assessReq.request.method).toBe('POST');
    expect(assessReq.request.body.criteria[0].status).toBe('Observed');
    assessReq.flush({
      merchantName: 'Northstar Retail',
      pageUrl: 'https://northstar.example.com/item',
      decisionClarityScore: 85,
      maxPossibleScore: 100,
      verifiedCoveragePercent: 100,
      clarityBand: 'High Clarity',
      summary: 'Northstar Retail achieved 85/100.',
      linkedEvidenceCount: 0,
      activeHighSeverityEvidenceCount: 0,
      criteriaBreakdown: [
        {
          criterionId: 'PRICE-DISCLOSURE',
          label: 'Upfront Total Price Disclosure',
          weight: 25,
          status: 'Observed',
          earnedPoints: 25,
          rationale: 'Positive transparency evidence observed.',
          evidenceNote: null
        }
      ],
      priorityActions: ['All transparency criteria verified cleanly.'],
      capabilities: [
        {
          capability: 'Live merchant crawling & external trust-registry lookup',
          available: false,
          detail: 'Not available on this host.'
        }
      ],
      disclaimer: 'User-verified criteria summary.'
    });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('85 / 100');
    expect(text).toContain('High Clarity');
    expect(text).toContain('Unavailable');
  });
});
