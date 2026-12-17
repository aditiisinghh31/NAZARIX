import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { API_BASE_URL } from '../../config/api.config';
import { EthicalMirrorApiService } from '../../services/ethical-mirror-api.service';
import { EvidenceStudioComponent } from './evidence-studio.component';

describe('EvidenceStudioComponent', () => {
  const baseUrl = 'http://localhost:5239';
  let httpMock: HttpTestingController;
  let mirrorApi: EthicalMirrorApiService;

  const sampleRecords = [
    {
      id: 'rec-1',
      ownerId: 'user-1',
      evidenceId: 'EV-1',
      ruleId: 'CHG-001',
      category: 'Hidden or additional charges',
      severity: 'High' as const,
      evidence: 'convenience fee',
      context: 'Convenience fee added at checkout.',
      sourceStart: 0,
      sourceEnd: 15,
      explanation: 'Hidden charge.',
      recommendation: 'Verify full checkout price.',
      pageUrl: 'https://shop.example.com/cart',
      reviewStatus: 'Needs Review' as const,
      savedAtUtc: '2026-12-17T10:00:00Z',
      rowVersion: 'AAAAAAAAAQE='
    },
    {
      id: 'rec-2',
      ownerId: 'user-1',
      evidenceId: 'EV-2',
      ruleId: 'URG-001',
      category: 'Urgency pressure',
      severity: 'Medium' as const,
      evidence: 'hurry',
      context: 'Hurry up!',
      sourceStart: 0,
      sourceEnd: 5,
      explanation: 'Urgency nudge.',
      recommendation: 'Compare alternatives.',
      pageUrl: null,
      reviewStatus: 'Reviewed' as const,
      savedAtUtc: '2026-12-17T09:00:00Z',
      rowVersion: 'AAAAAAAAAQI='
    }
  ];

  beforeEach(async () => {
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

    await TestBed.configureTestingModule({
      imports: [EvidenceStudioComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    mirrorApi = TestBed.inject(EthicalMirrorApiService);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    mirrorApi.clearSessionAssessment();
    globalThis.localStorage?.clear();
    httpMock.verify();
  });

  it('should filter evidence items, show unevaluated clarity notice, and download English PDF', () => {
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:http://localhost/report');
    vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {});

    const fixture = TestBed.createComponent(EvidenceStudioComponent);
    const comp = fixture.componentInstance;
    fixture.detectChanges();

    httpMock.expectOne(`${baseUrl}/api/evidence`).flush({
      totalRecords: 2,
      records: sampleRecords
    });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Decision Clarity Score: Not evaluated yet');

    comp.statusFilter.set('Reviewed');
    expect(comp.filteredEvidence().length).toBe(1);
    expect(comp.filteredEvidence()[0].id).toBe('rec-2');

    comp.downloadPdfReport();
    expect(comp.generatingPdf()).toBe(true);

    const pdfReq = httpMock.expectOne(`${baseUrl}/api/evidence/report/pdf`);
    expect(pdfReq.request.body.language).toBe('en');
    expect(pdfReq.request.body.reviewStatusFilter).toBe('Reviewed');
    expect(pdfReq.request.body.clarityAssessment).toBeNull();
    pdfReq.flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));
    fixture.detectChanges();

    expect(comp.generatingPdf()).toBe(false);
    expect(comp.exportMessage()).toContain('nazarix-evidence-report-en.pdf');
  });

  it('should attach evaluated Ethical Mirror score for Hindi PDF and surface Blob error details', async () => {
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:http://localhost/report-hi');
    vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {});

    mirrorApi.recordSessionAssessment(
      {
        merchantName: 'Northstar Store',
        pageUrl: 'https://shop.example.com/cart',
        criteria: [{ criterionId: 'PRICE-DISCLOSURE', status: 'Observed' }]
      },
      {
        merchantName: 'Northstar Store',
        pageUrl: 'https://shop.example.com/cart',
        decisionClarityScore: 25,
        maxPossibleScore: 100,
        verifiedCoveragePercent: 17,
        clarityBand: 'Low Clarity',
        summary: 'Summary',
        linkedEvidenceCount: 1,
        activeHighSeverityEvidenceCount: 1,
        criteriaBreakdown: [],
        priorityActions: [],
        capabilities: [],
        disclaimer: 'Disclaimer'
      }
    );

    const fixture = TestBed.createComponent(EvidenceStudioComponent);
    const comp = fixture.componentInstance;
    fixture.detectChanges();

    httpMock.expectOne(`${baseUrl}/api/evidence`).flush({
      totalRecords: 1,
      records: [sampleRecords[0]]
    });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Northstar Store: 25/100');

    comp.reportForm.controls.language.setValue('hi');
    comp.downloadPdfReport();

    const hiReq = httpMock.expectOne(`${baseUrl}/api/evidence/report/pdf`);
    expect(hiReq.request.body.language).toBe('hi');
    expect(hiReq.request.body.clarityAssessment?.merchantName).toBe('Northstar Store');
    hiReq.flush(new Blob(['{"detail":"No matching records."}'], { type: 'application/problem+json' }), {
      status: 400,
      statusText: 'Bad Request'
    });

    await new Promise(resolve => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(comp.generatingPdf()).toBe(false);
    expect(comp.pdfError()).toBe('No matching records.');
  });
});
