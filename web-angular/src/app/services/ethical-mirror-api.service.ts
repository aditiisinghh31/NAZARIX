import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { AnalysisCapability } from './visual-truth-api.service';

export type CriterionStatus =
  | 'Observed'
  | 'Unclear'
  | 'ViolationObserved'
  | 'Unverified';

export interface EthicalCriterionDefinition {
  criterionId: string;
  label: string;
  description: string;
  weight: number;
}

export interface EthicalCriterionInput {
  criterionId: string;
  status: CriterionStatus;
  evidenceNote?: string | null;
}

export interface AssessMerchantPayload {
  merchantName: string;
  pageUrl?: string | null;
  criteria: EthicalCriterionInput[];
}

export interface EthicalCriterionResult {
  criterionId: string;
  label: string;
  weight: number;
  status: CriterionStatus;
  earnedPoints: number;
  rationale: string;
  evidenceNote: string | null;
}

export interface EthicalMirrorAssessmentResponse {
  merchantName: string;
  pageUrl: string | null;
  decisionClarityScore: number;
  maxPossibleScore: number;
  verifiedCoveragePercent: number;
  clarityBand: string;
  summary: string;
  linkedEvidenceCount: number;
  activeHighSeverityEvidenceCount: number;
  criteriaBreakdown: EthicalCriterionResult[];
  priorityActions: string[];
  capabilities: AnalysisCapability[];
  disclaimer: string;
}

@Injectable({ providedIn: 'root' })
export class EthicalMirrorApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  readonly latestAssessment = signal<{
    request: AssessMerchantPayload;
    response: EthicalMirrorAssessmentResponse;
  } | null>(null);

  recordSessionAssessment(
    request: AssessMerchantPayload,
    response: EthicalMirrorAssessmentResponse
  ): void {
    this.latestAssessment.set({ request, response });
  }

  clearSessionAssessment(): void {
    this.latestAssessment.set(null);
  }

  getCriteria(): Observable<EthicalCriterionDefinition[]> {
    return this.http.get<EthicalCriterionDefinition[]>(
      `${this.baseUrl}/api/v1/ethical-mirror/criteria`
    );
  }

  assess(payload: AssessMerchantPayload): Observable<EthicalMirrorAssessmentResponse> {
    return this.http.post<EthicalMirrorAssessmentResponse>(
      `${this.baseUrl}/api/v1/ethical-mirror/assess`,
      payload
    );
  }
}
