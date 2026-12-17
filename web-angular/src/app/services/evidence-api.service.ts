import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { AssessMerchantPayload } from './ethical-mirror-api.service';

export type ReviewStatus = 'Needs Review' | 'Reviewed' | 'Dismissed';
export type ReportLanguage = 'en' | 'hi' | 'bilingual';

export interface GenerateEvidenceReportPayload {
  language: ReportLanguage;
  reviewStatusFilter?: ReviewStatus | null;
  severityFilter?: 'High' | 'Medium' | 'Low' | null;
  evidenceIds?: string[] | null;
  complaintTitle?: string | null;
  merchantName?: string | null;
  pageUrl?: string | null;
  clarityAssessment?: AssessMerchantPayload | null;
}

export const REVIEW_STATUSES: readonly ReviewStatus[] = [
  'Needs Review',
  'Reviewed',
  'Dismissed'
];

export interface SavedEvidenceItem {
  id: string;
  ownerId: string;
  evidenceId: string;
  ruleId: string;
  category: string;
  severity: 'High' | 'Medium' | 'Low';
  evidence: string;
  context: string;
  sourceStart: number;
  sourceEnd: number;
  explanation: string;
  recommendation: string;
  pageUrl: string | null;
  reviewStatus: ReviewStatus;
  savedAtUtc: string;
  rowVersion?: string | null;
}

export interface CreateSavedEvidencePayload {
  evidenceId: string;
  ruleId: string;
  category: string;
  severity: 'High' | 'Medium' | 'Low';
  evidence: string;
  context: string;
  sourceStart: number;
  sourceEnd: number;
  explanation: string;
  recommendation: string;
  pageUrl?: string | null;
  reviewStatus?: ReviewStatus;
}

export interface EvidenceListResponse {
  totalRecords: number;
  records: SavedEvidenceItem[];
}

export interface ApiHealthResponse {
  status: string;
  database: string;
  service: string;
}

@Injectable({ providedIn: 'root' })
export class EvidenceApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getHealth(): Observable<ApiHealthResponse> {
    return this.http.get<ApiHealthResponse>(`${this.baseUrl}/api/health`);
  }

  getAll(): Observable<EvidenceListResponse> {
    return this.http.get<EvidenceListResponse>(`${this.baseUrl}/api/evidence`);
  }

  create(payload: CreateSavedEvidencePayload): Observable<SavedEvidenceItem> {
    return this.http.post<SavedEvidenceItem>(
      `${this.baseUrl}/api/evidence`,
      payload
    );
  }

  updateReviewStatus(
    id: string,
    reviewStatus: ReviewStatus,
    rowVersion?: string | null
  ): Observable<SavedEvidenceItem> {
    return this.http.patch<SavedEvidenceItem>(
      `${this.baseUrl}/api/evidence/${id}/review`,
      rowVersion ? { reviewStatus, rowVersion } : { reviewStatus }
    );
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/api/evidence/${id}`);
  }

  clearAll(): Observable<{ deletedCount: number }> {
    return this.http.delete<{ deletedCount: number }>(
      `${this.baseUrl}/api/evidence`,
      { params: { confirm: 'true' } }
    );
  }

  downloadPdfReport(payload: GenerateEvidenceReportPayload): Observable<Blob> {
    return this.http.post(`${this.baseUrl}/api/evidence/report/pdf`, payload, {
      responseType: 'blob'
    });
  }
}
