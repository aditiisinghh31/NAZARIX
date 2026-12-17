import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { Finding } from './scanner.service';

export interface AnalysisCapability {
  capability: string;
  available: boolean;
  detail: string;
}

export interface VisualTruthImageMetadata {
  fileName: string;
  detectedFormat: string;
  contentType: string;
  fileSizeBytes: number;
  sha256: string;
  width: number | null;
  height: number | null;
  hasEmbeddedMetadata: boolean;
  resolutionAssessment: string;
}

export interface VisualTruthAnalysisResponse {
  validated: boolean;
  image: VisualTruthImageMetadata;
  findings: Finding[];
  workflowNotes: string[];
  capabilities: AnalysisCapability[];
  disclaimer: string;
  extractedOcrText?: string | null;
}

@Injectable({ providedIn: 'root' })
export class VisualTruthApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  analyze(
    file: File,
    pageUrl: string | null,
    promotionalText: string | null
  ): Observable<VisualTruthAnalysisResponse> {
    const formData = new FormData();
    formData.append('image', file, file.name);

    if (pageUrl?.trim()) {
      formData.append('pageUrl', pageUrl.trim());
    }

    if (promotionalText?.trim()) {
      formData.append('promotionalText', promotionalText.trim());
    }

    return this.http.post<VisualTruthAnalysisResponse>(
      `${this.baseUrl}/api/v1/visual-truth/analyze`,
      formData
    );
  }
}
