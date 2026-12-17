import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { ReviewStatus, SavedEvidenceItem } from './evidence-api.service';

export interface AdminOverview {
  totalUsers: number;
  lockedUsers: number;
  totalSavedEvidence: number;
  needsReviewCount: number;
  reviewedCount: number;
  dismissedCount: number;
  highSeverityCount: number;
  legacyImportBatchesCount: number;
  legacyEvidenceRecordsCount: number;
  auditLogsCount: number;
}

export interface AdminUserSummary {
  id: string;
  email: string;
  displayName: string;
  roles: string[];
  isLockedOut: boolean;
  lockoutEndUtc: string | null;
  savedEvidenceCount: number;
}

export interface AuditLogEntry {
  id: string;
  actorUserId: string | null;
  actorEmail: string | null;
  action: string;
  entityType: string;
  entityId: string;
  summary: string;
  metadataJson: string | null;
  createdAtUtc: string;
}

export interface LegacyImportBatch {
  id: string;
  sourceDatabaseName: string;
  sourceFileSha256: string;
  sourceSchemaVariant: string;
  recordsRead: number;
  recordsImported: number;
  recordsSkippedExistingId: number;
  duplicateFlaggedCount: number;
  status: string;
  executedAtUtc: string;
}

export interface LegacyEvidenceRecord {
  id: string;
  legacyImportBatchId: string;
  legacySecondaryId: string | null;
  sourceDatabase: string;
  rawPageUrl: string | null;
  category: string;
  indicatorsJson: string;
  explanation: string;
  confidence: number;
  confidenceLabel: string;
  reviewStatus: string;
  originalCreatedAtUtc: string;
  contentFingerprintSha256: string;
  possibleDuplicateOfId: string | null;
  duplicateReviewStatus: string;
}

export interface LegacyEvidenceOverview {
  totalBatches: number;
  totalRecords: number;
  flaggedDuplicatesCount: number;
  batches: LegacyImportBatch[];
  records: LegacyEvidenceRecord[];
}

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getOverview(): Observable<AdminOverview> {
    return this.http.get<AdminOverview>(`${this.baseUrl}/api/v1/admin/overview`);
  }

  getUsers(): Observable<AdminUserSummary[]> {
    return this.http.get<AdminUserSummary[]>(`${this.baseUrl}/api/v1/admin/users`);
  }

  updateUserRoles(userId: string, roles: string[]): Observable<AdminUserSummary> {
    return this.http.put<AdminUserSummary>(
      `${this.baseUrl}/api/v1/admin/users/${userId}/roles`,
      { roles }
    );
  }

  setUserLockout(userId: string, locked: boolean, reason?: string): Observable<AdminUserSummary> {
    return this.http.patch<AdminUserSummary>(
      `${this.baseUrl}/api/v1/admin/users/${userId}/lockout`,
      { locked, reason: reason ?? null }
    );
  }

  getAuditEvidence(limit = 100): Observable<{ totalRecords: number; records: SavedEvidenceItem[] }> {
    return this.http.get<{ totalRecords: number; records: SavedEvidenceItem[] }>(
      `${this.baseUrl}/api/v1/evidence/audit?limit=${limit}`
    );
  }

  moderateEvidence(
    evidenceId: string,
    reviewStatus: ReviewStatus,
    reason?: string
  ): Observable<SavedEvidenceItem> {
    return this.http.patch<SavedEvidenceItem>(
      `${this.baseUrl}/api/v1/admin/evidence/${evidenceId}/moderate`,
      { reviewStatus, reason: reason ?? null }
    );
  }

  getAuditLogs(limit = 100): Observable<AuditLogEntry[]> {
    return this.http.get<AuditLogEntry[]>(
      `${this.baseUrl}/api/v1/admin/audit-logs?limit=${limit}`
    );
  }

  getLegacyEvidence(limit = 100): Observable<LegacyEvidenceOverview> {
    return this.http.get<LegacyEvidenceOverview>(
      `${this.baseUrl}/api/v1/admin/legacy-evidence?limit=${limit}`
    );
  }
}
