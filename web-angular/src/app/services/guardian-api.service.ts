import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { SavedEvidenceItem } from './evidence-api.service';
import { AnalysisCapability } from './visual-truth-api.service';

export interface GuardianAlert {
  alertId: string;
  category: string;
  highestSeverity: 'High' | 'Medium' | 'Low' | string;
  totalCount: number;
  needsReviewCount: number;
  reviewedCount: number;
  dismissedCount: number;
  riskSummary: string;
  recommendedAction: string;
  latestObservedUtc: string;
}

export interface GuardianRecommendation {
  category: string;
  priority: 'High' | 'Medium' | 'Low' | string;
  action: string;
  relatedFindingsCount: number;
}

export interface ConsumerGuardianSummaryResponse {
  riskPosture: string;
  totalSavedFindings: number;
  needsReviewCount: number;
  reviewedCount: number;
  dismissedCount: number;
  highSeverityCount: number;
  mediumSeverityCount: number;
  lowSeverityCount: number;
  alerts: GuardianAlert[];
  recommendations: GuardianRecommendation[];
  history: SavedEvidenceItem[];
  capabilities: AnalysisCapability[];
  disclaimer: string;
}

@Injectable({ providedIn: 'root' })
export class GuardianApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getSummary(): Observable<ConsumerGuardianSummaryResponse> {
    return this.http.get<ConsumerGuardianSummaryResponse>(
      `${this.baseUrl}/api/v1/guardian/summary`
    );
  }
}
