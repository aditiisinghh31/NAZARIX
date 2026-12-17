import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { extractApiErrorMessage } from '../../interceptors/error.interceptor';
import { AuthService } from '../../services/auth.service';
import {
  REVIEW_STATUSES,
  ReviewStatus,
  SavedEvidenceItem
} from '../../services/evidence-api.service';
import { EvidenceStateService } from '../../services/evidence-state.service';
import {
  ConsumerGuardianSummaryResponse,
  GuardianApiService
} from '../../services/guardian-api.service';
import { CapabilitiesPanelComponent } from '../shared/capabilities-panel.component';

@Component({
  selector: 'app-consumer-guardian',
  standalone: true,
  imports: [RouterLink, DatePipe, CapabilitiesPanelComponent],
  template: `
    <div class="welcome-row">
      <div>
        <h1>Consumer Guardian<span class="heading-period">.</span></h1>
        <p class="subtitle">
          Review consumer risk alerts, actionable recommendations, and persisted finding history scoped to your account.
        </p>
      </div>
      <div class="date-chip">RISK POSTURE <span>·</span> SAVED EVIDENCE FEED</div>
    </div>

    @if (!auth.isAuthenticated()) {
      <section class="results-section">
        <div class="scanner-empty-state mt-0">
          <span>⬡</span>
          <div>
            <strong>Sign in to inspect your personal Consumer Guardian feed</strong>
            <p>
              NAZARIX does not fabricate alerts or mock risk history for guests. Sign in to aggregate alerts and recommendations from your persisted Evidence Studio records.
            </p>
          </div>
        </div>

        <div class="scanner-actions">
          <a routerLink="/login" class="primary-btn auth-link">Sign in to Consumer Guardian →</a>
          <a routerLink="/scanner" class="secondary-btn auth-link">Run guest Smart Scanner</a>
        </div>
      </section>
    } @else {
      <section class="results-section">
        <div class="results-heading">
          <div>
            <span class="panel-kicker">GUARDIAN COMMAND CENTER</span>
            <h2>
              @if (summary(); as data) {
                Posture: {{ data.riskPosture }}
              } @else {
                Loading Consumer Guardian summary...
              }
            </h2>
            <p>
              Aggregates persisted findings captured across Smart Scanner and Visual Truth Lens.
            </p>
          </div>
          <div class="evidence-header-actions">
            <button
              type="button"
              class="secondary-btn"
              [disabled]="loading()"
              (click)="loadSummary()">
              {{ loading() ? 'Refreshing...' : 'Refresh summary' }}
            </button>
            <button type="button" class="primary-btn" style="margin-top: 0;" (click)="goTo('/evidence')">
              Open Evidence Studio →
            </button>
          </div>
        </div>

        @if (errorMessage()) {
          <div class="api-error-banner" role="alert">
            {{ errorMessage() }}
          </div>
        }

        @if (evidenceState.evidenceError()) {
          <div class="api-error-banner" role="alert">
            {{ evidenceState.evidenceError() }}
          </div>
        }

        @if (summary(); as data) {
          <div class="row g-3 mt-2">
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Saved Findings</span>
                <strong>{{ data.totalSavedFindings }}</strong>
                <small>Persisted to your vault</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Needs Review</span>
                <strong>{{ data.needsReviewCount }}</strong>
                <small>Active open alerts</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>High Severity</span>
                <strong>{{ data.highSeverityCount }}</strong>
                <small>Total high-attention records</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Reviewed / Dismissed</span>
                <strong>{{ data.reviewedCount + data.dismissedCount }}</strong>
                <small>Triaged by human review</small>
              </div>
            </div>
          </div>

          <div class="mt-4">
            <span class="panel-kicker">CONSUMER RISK ALERTS</span>
            @if (data.alerts.length === 0) {
              <div class="empty-results">
                <span>✓</span>
                <h3>No saved risk alerts yet</h3>
                <p>
                  Run Smart Scanner or Visual Truth Lens and save findings to Evidence Studio to generate personalized Consumer Guardian alerts.
                </p>
              </div>
            } @else {
              @for (alert of data.alerts; track alert.alertId) {
                <article class="finding-card">
                  <div class="finding-top">
                    <div>
                      <span class="finding-label">{{ alert.alertId }} · LATEST {{ alert.latestObservedUtc | date:'mediumDate' }}</span>
                      <h3>{{ alert.category }}</h3>
                    </div>
                    <div class="finding-badges">
                      <span class="result-count">{{ alert.needsReviewCount }} open / {{ alert.totalCount }} total</span>
                      <span
                        class="severity"
                        [class.high]="alert.highestSeverity === 'High'"
                        [class.medium]="alert.highestSeverity === 'Medium'"
                        [class.low]="alert.highestSeverity === 'Low'">
                        {{ alert.highestSeverity }} risk
                      </span>
                    </div>
                  </div>
                  <p class="mt-2">{{ alert.riskSummary }}</p>
                  <div class="recommendation">
                    <strong>Recommended safeguard:</strong>
                    {{ alert.recommendedAction }}
                  </div>
                </article>
              }
            }
          </div>

          @if (data.recommendations.length > 0) {
            <div class="mt-4">
              <span class="panel-kicker">ACTIONABLE RECOMMENDATIONS</span>
              <div class="row g-3 mt-1">
                @for (rec of data.recommendations; track rec.category + ':' + rec.action) {
                  <div class="col-12 col-md-6">
                    <div class="finding-card h-100 mt-0">
                      <div class="d-flex justify-content-between align-items-center gap-2 mb-2">
                        <span class="finding-label">{{ rec.category }}</span>
                        <span
                          class="severity"
                          [class.high]="rec.priority === 'High'"
                          [class.medium]="rec.priority === 'Medium'"
                          [class.low]="rec.priority === 'Low'">
                          {{ rec.priority }} priority
                        </span>
                      </div>
                      <p class="mb-1">{{ rec.action }}</p>
                      <small class="text-secondary">
                        Backed by {{ rec.relatedFindingsCount }} saved finding(s)
                      </small>
                    </div>
                  </div>
                }
              </div>
            </div>
          }

          <div class="mt-4">
            <div class="d-flex justify-content-between align-items-end gap-3 flex-wrap mb-2">
              <div>
                <span class="panel-kicker">SAVED FINDING HISTORY</span>
                <h3 class="h5 mt-1 mb-0">Filter & triage persisted findings</h3>
              </div>
              <div class="d-flex gap-2 flex-wrap">
                <select
                  aria-label="Filter by review status"
                  class="form-select nazarix-control w-auto"
                  [value]="statusFilter()"
                  (change)="statusFilter.set($any($event.target).value)">
                  <option value="All">All statuses</option>
                  @for (status of reviewStatuses; track status) {
                    <option [value]="status">{{ status }}</option>
                  }
                </select>
                <select
                  aria-label="Filter by severity"
                  class="form-select nazarix-control w-auto"
                  [value]="severityFilter()"
                  (change)="severityFilter.set($any($event.target).value)">
                  <option value="All">All severities</option>
                  <option value="High">High</option>
                  <option value="Medium">Medium</option>
                  <option value="Low">Low</option>
                </select>
              </div>
            </div>

            @if (filteredHistory().length === 0) {
              <div class="scanner-empty-state">
                <span>▤</span>
                <div>
                  <strong>No saved findings match your active filters</strong>
                  <p>Adjust the status or severity filter above to view your saved history.</p>
                </div>
              </div>
            } @else {
              @for (item of filteredHistory(); track item.id) {
                <article class="finding-card">
                  <div class="finding-top">
                    <div>
                      <span class="finding-label">{{ item.ruleId }} · {{ item.savedAtUtc | date:'medium' }}</span>
                      <h3>{{ item.category }}</h3>
                      @if (item.pageUrl) {
                        <p class="evidence-url">{{ item.pageUrl }}</p>
                      }
                    </div>
                    <div class="finding-badges">
                      <span
                        class="review-badge"
                        [class.reviewed]="item.reviewStatus === 'Reviewed'"
                        [class.dismissed]="item.reviewStatus === 'Dismissed'">
                        {{ item.reviewStatus }}
                      </span>
                      <span
                        class="severity"
                        [class.high]="item.severity === 'High'"
                        [class.medium]="item.severity === 'Medium'"
                        [class.low]="item.severity === 'Low'">
                        {{ item.severity }} attention
                      </span>
                    </div>
                  </div>
                  <div class="evidence-box">
                    <span>CAPTURED PHRASE</span>
                    <strong>“{{ item.evidence }}”</strong>
                  </div>
                  <p>{{ item.explanation }}</p>
                  <div class="evidence-actions evidence-studio-actions">
                    <label class="review-select-label">
                      <span>TRIAGE STATUS</span>
                      <select
                        aria-label="Update finding status"
                        class="form-select nazarix-control w-auto"
                        [value]="item.reviewStatus"
                        [disabled]="evidenceState.isUpdating(item.id)"
                        (change)="updateItemStatus(item, $any($event.target).value)">
                        @for (status of reviewStatuses; track status) {
                          <option [value]="status">{{ status }}</option>
                        }
                      </select>
                    </label>
                  </div>
                </article>
              }
            }
          </div>

          <app-capabilities-panel
            [capabilities]="data.capabilities"
            title="Consumer Guardian capabilities" />

          <div class="integrity-note">
            <span>✳</span>
            <p>
              <strong>Guardian transparency:</strong>
              {{ data.disclaimer }}
            </p>
          </div>
        }
      </section>
    }
  `
})
export class ConsumerGuardianComponent implements OnInit {
  private readonly router = inject(Router);
  private readonly guardianApi = inject(GuardianApiService);
  readonly auth = inject(AuthService);
  readonly evidenceState = inject(EvidenceStateService);

  readonly reviewStatuses = REVIEW_STATUSES;
  readonly summary = signal<ConsumerGuardianSummaryResponse | null>(null);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly statusFilter = signal<'All' | ReviewStatus>('All');
  readonly severityFilter = signal<'All' | 'High' | 'Medium' | 'Low'>('All');

  readonly filteredHistory = computed(() => {
    const items = this.summary()?.history ?? [];
    const status = this.statusFilter();
    const severity = this.severityFilter();

    return items.filter(item => {
      const statusOk = status === 'All' || item.reviewStatus === status;
      const severityOk = severity === 'All' || item.severity === severity;
      return statusOk && severityOk;
    });
  });

  ngOnInit(): void {
    if (this.auth.isAuthenticated()) {
      this.loadSummary();
    }
  }

  loadSummary(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.guardianApi.getSummary().subscribe({
      next: response => {
        this.summary.set(response);
        this.loading.set(false);
      },
      error: err => {
        this.errorMessage.set(
          extractApiErrorMessage(err, 'Could not load Consumer Guardian summary.')
        );
        this.loading.set(false);
      }
    });
  }

  updateItemStatus(item: SavedEvidenceItem, nextStatus: ReviewStatus): void {
    if (item.reviewStatus === nextStatus) {
      return;
    }

    this.evidenceState.updateReviewStatus(item, nextStatus, () => this.loadSummary());
  }

  goTo(path: string): void {
    void this.router.navigate([path]);
  }
}
