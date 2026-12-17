import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { extractApiErrorMessage } from '../interceptors/error.interceptor';
import { AuthService } from './auth.service';
import {
  EvidenceApiService,
  REVIEW_STATUSES,
  ReviewStatus,
  SavedEvidenceItem
} from './evidence-api.service';
import { Finding } from './scanner.service';

@Injectable({ providedIn: 'root' })
export class EvidenceStateService {
  private readonly evidenceApi = inject(EvidenceApiService);
  private readonly auth = inject(AuthService);

  readonly savedEvidence = signal<SavedEvidenceItem[]>([]);
  readonly evidenceLoading = signal(false);
  readonly evidenceError = signal<string | null>(null);
  readonly saveError = signal<string | null>(null);
  readonly savingKeys = signal<string[]>([]);
  readonly updatingIds = signal<string[]>([]);
  readonly clearingEvidence = signal(false);
  readonly apiStatusLabel = signal<'API ONLINE' | 'API DEGRADED' | 'API OFFLINE'>('API OFFLINE');

  readonly reviewStatuses = REVIEW_STATUSES;

  checkApiHealth(): void {
    this.evidenceApi.getHealth().subscribe({
      next: health => {
        this.apiStatusLabel.set(
          health.status === 'online' ? 'API ONLINE' : 'API DEGRADED'
        );
      },
      error: (err: HttpErrorResponse) => {
        this.apiStatusLabel.set(err.status === 503 ? 'API DEGRADED' : 'API OFFLINE');
      }
    });
  }

  loadEvidence(): void {
    if (!this.auth.isAuthenticated()) {
      this.savedEvidence.set([]);
      return;
    }

    this.evidenceLoading.set(true);
    this.evidenceError.set(null);

    this.evidenceApi.getAll().subscribe({
      next: response => {
        this.savedEvidence.set(response.records ?? []);
        this.evidenceLoading.set(false);
        this.apiStatusLabel.set('API ONLINE');
      },
      error: err => {
        this.evidenceError.set(
          extractApiErrorMessage(err, 'Could not load persisted evidence from Nazarix API.')
        );
        this.evidenceLoading.set(false);
      }
    });
  }

  addToEvidence(finding: Finding, pageUrl: string | null): void {
    const key = this.findingKey(finding, pageUrl);
    if (this.isSaved(finding, pageUrl) || this.isSaving(finding, pageUrl)) {
      return;
    }

    this.saveError.set(null);
    this.savingKeys.update(keys => [...keys, key]);

    this.evidenceApi
      .create({
        evidenceId: finding.evidenceId,
        ruleId: finding.ruleId,
        category: finding.category,
        severity: finding.severity,
        evidence: finding.evidence,
        context: finding.context,
        sourceStart: finding.sourceStart,
        sourceEnd: finding.sourceEnd,
        explanation: finding.explanation,
        recommendation: finding.recommendation,
        pageUrl
      })
      .subscribe({
        next: created => {
          this.savedEvidence.update(items => [created, ...items]);
          this.savingKeys.update(keys => keys.filter(k => k !== key));
          this.apiStatusLabel.set('API ONLINE');
        },
        error: err => {
          this.saveError.set(
            extractApiErrorMessage(err, 'Could not save evidence to Nazarix API.')
          );
          this.savingKeys.update(keys => keys.filter(k => k !== key));
        }
      });
  }

  updateReviewStatus(
    item: SavedEvidenceItem,
    status: ReviewStatus,
    onUpdated?: () => void
  ): void {
    if (item.reviewStatus === status || this.isUpdating(item.id)) {
      return;
    }

    this.evidenceError.set(null);
    this.updatingIds.update(ids => [...ids, item.id]);

    this.evidenceApi.updateReviewStatus(item.id, status, item.rowVersion).subscribe({
      next: updated => {
        this.savedEvidence.update(items =>
          items.map(existing => (existing.id === updated.id ? updated : existing))
        );
        this.updatingIds.update(ids => ids.filter(id => id !== item.id));
        onUpdated?.();
      },
      error: err => {
        this.evidenceError.set(
          extractApiErrorMessage(err, 'Could not update review status.')
        );
        this.updatingIds.update(ids => ids.filter(id => id !== item.id));
      }
    });
  }

  removeFromEvidence(item: SavedEvidenceItem): void {
    if (this.isUpdating(item.id)) {
      return;
    }

    this.evidenceError.set(null);
    this.updatingIds.update(ids => [...ids, item.id]);

    this.evidenceApi.delete(item.id).subscribe({
      next: () => {
        this.savedEvidence.update(items =>
          items.filter(existing => existing.id !== item.id)
        );
        this.updatingIds.update(ids => ids.filter(id => id !== item.id));
      },
      error: err => {
        this.evidenceError.set(
          extractApiErrorMessage(err, 'Could not remove evidence record.')
        );
        this.updatingIds.update(ids => ids.filter(id => id !== item.id));
      }
    });
  }

  clearEvidence(): void {
    if (this.clearingEvidence() || this.savedEvidence().length === 0) {
      return;
    }

    this.evidenceError.set(null);
    this.clearingEvidence.set(true);

    this.evidenceApi.clearAll().subscribe({
      next: () => {
        this.savedEvidence.set([]);
        this.clearingEvidence.set(false);
      },
      error: err => {
        this.evidenceError.set(
          extractApiErrorMessage(err, 'Could not clear evidence collection.')
        );
        this.clearingEvidence.set(false);
      }
    });
  }

  resetSessionState(): void {
    this.savedEvidence.set([]);
    this.evidenceError.set(null);
    this.saveError.set(null);
  }

  isSaved(finding: Finding, pageUrl: string | null): boolean {
    return this.savedEvidence().some(
      item =>
        item.ruleId === finding.ruleId &&
        item.sourceStart === finding.sourceStart &&
        item.sourceEnd === finding.sourceEnd &&
        item.evidence === finding.evidence &&
        item.context === finding.context &&
        item.pageUrl === pageUrl
    );
  }

  isSaving(finding: Finding, pageUrl: string | null): boolean {
    return this.savingKeys().includes(this.findingKey(finding, pageUrl));
  }

  isUpdating(id: string): boolean {
    return this.updatingIds().includes(id);
  }

  private findingKey(finding: Finding, pageUrl: string | null): string {
    return `${finding.ruleId}:${finding.sourceStart}:${finding.sourceEnd}:${pageUrl ?? ''}`;
  }
}
