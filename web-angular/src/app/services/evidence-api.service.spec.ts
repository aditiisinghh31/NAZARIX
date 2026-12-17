import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../config/api.config';
import {
  CreateSavedEvidencePayload,
  EvidenceApiService,
  SavedEvidenceItem
} from './evidence-api.service';

describe('EvidenceApiService', () => {
  let service: EvidenceApiService;
  let httpMock: HttpTestingController;
  const baseUrl = 'http://localhost:5239';

  const sampleItem: SavedEvidenceItem = {
    id: '11111111-1111-1111-1111-111111111111',
    ownerId: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
    evidenceId: 'EV-URG-001-0',
    ruleId: 'URG-001',
    category: 'Urgency pressure',
    severity: 'Medium',
    evidence: 'Hurry',
    context: 'Hurry! Limited time.',
    sourceStart: 0,
    sourceEnd: 5,
    explanation: 'Urgency language.',
    recommendation: 'Verify deadline.',
    pageUrl: 'https://example.com/product',
    reviewStatus: 'Needs Review',
    savedAtUtc: '2026-12-17T00:00:00Z'
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    });

    service = TestBed.inject(EvidenceApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should check API health via GET /api/health', () => {
    let result: unknown;
    service.getHealth().subscribe(res => (result = res));

    const req = httpMock.expectOne(`${baseUrl}/api/health`);
    expect(req.request.method).toBe('GET');
    req.flush({ status: 'online', database: 'connected', service: 'Nazarix.Api' });

    expect(result).toEqual({
      status: 'online',
      database: 'connected',
      service: 'Nazarix.Api'
    });
  });

  it('should load all evidence via GET /api/evidence', () => {
    let total = -1;
    service.getAll().subscribe(res => (total = res.totalRecords));

    const req = httpMock.expectOne(`${baseUrl}/api/evidence`);
    expect(req.request.method).toBe('GET');
    req.flush({ totalRecords: 1, records: [sampleItem] });

    expect(total).toBe(1);
  });

  it('should create evidence via POST /api/evidence', () => {
    const payload: CreateSavedEvidencePayload = {
      evidenceId: sampleItem.evidenceId,
      ruleId: sampleItem.ruleId,
      category: sampleItem.category,
      severity: sampleItem.severity,
      evidence: sampleItem.evidence,
      context: sampleItem.context,
      sourceStart: sampleItem.sourceStart,
      sourceEnd: sampleItem.sourceEnd,
      explanation: sampleItem.explanation,
      recommendation: sampleItem.recommendation,
      pageUrl: sampleItem.pageUrl
    };

    let created: SavedEvidenceItem | undefined;
    service.create(payload).subscribe(res => (created = res));

    const req = httpMock.expectOne(`${baseUrl}/api/evidence`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush(sampleItem);

    expect(created).toEqual(sampleItem);
  });

  it('should update review status via PATCH /api/evidence/{id}/review', () => {
    let updated: SavedEvidenceItem | undefined;
    service
      .updateReviewStatus(sampleItem.id, 'Reviewed', 'AAAAAAAAAQE=')
      .subscribe(res => (updated = res));

    const req = httpMock.expectOne(`${baseUrl}/api/evidence/${sampleItem.id}/review`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({
      reviewStatus: 'Reviewed',
      rowVersion: 'AAAAAAAAAQE='
    });
    req.flush({ ...sampleItem, reviewStatus: 'Reviewed' });

    expect(updated?.reviewStatus).toBe('Reviewed');
  });

  it('should delete one evidence record via DELETE /api/evidence/{id}', () => {
    let completed = false;
    service.delete(sampleItem.id).subscribe(() => (completed = true));

    const req = httpMock.expectOne(`${baseUrl}/api/evidence/${sampleItem.id}`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);

    expect(completed).toBe(true);
  });

  it('should clear all evidence records via DELETE /api/evidence?confirm=true', () => {
    let deletedCount = 0;
    service.clearAll().subscribe(res => (deletedCount = res.deletedCount));

    const req = httpMock.expectOne(`${baseUrl}/api/evidence?confirm=true`);
    expect(req.request.method).toBe('DELETE');
    req.flush({ deletedCount: 2 });

    expect(deletedCount).toBe(2);
  });

  it('should request PDF blob via POST /api/evidence/report/pdf', () => {
    let resultBlob: Blob | undefined;
    service
      .downloadPdfReport({ language: 'hi', reviewStatusFilter: 'Needs Review' })
      .subscribe(res => (resultBlob = res));

    const req = httpMock.expectOne(`${baseUrl}/api/evidence/report/pdf`);
    expect(req.request.method).toBe('POST');
    expect(req.request.responseType).toBe('blob');
    expect(req.request.body).toEqual({
      language: 'hi',
      reviewStatusFilter: 'Needs Review'
    });
    const fakePdf = new Blob(['%PDF-1.4'], { type: 'application/pdf' });
    req.flush(fakePdf);

    expect(resultBlob).toBeInstanceOf(Blob);
  });
});
