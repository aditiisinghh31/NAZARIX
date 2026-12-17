import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { extractBlobErrorMessage } from '../../interceptors/error.interceptor';
import { EthicalMirrorApiService } from '../../services/ethical-mirror-api.service';
import {
  ReportLanguage,
  ReviewStatus,
  SavedEvidenceItem
} from '../../services/evidence-api.service';
import { EvidenceApiService } from '../../services/evidence-api.service';
import { EvidenceStateService } from '../../services/evidence-state.service';
import { optionalHttpUrlValidator } from '../../utils/url-validator';

@Component({
  selector: 'app-evidence-studio',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="welcome-row">
      <div>
        <h1>Evidence & Complaint Studio<span class="heading-period">.</span></h1>
        <p class="subtitle">
          Organise detected signals into a reviewable evidence collection and generate English or Hindi PDF complaint reports.
        </p>
      </div>
      <div class="date-chip">
        EVIDENCE VAULT <span>·</span> PERSISTED
      </div>
    </div>

    <section class="results-section" aria-live="polite">
      <div class="results-heading">
        <div>
          <span class="panel-kicker">EVIDENCE WORKSPACE</span>
          <h2>Your collected evidence</h2>
          <p>
            Review source text, update triage statuses with optimistic concurrency protection, and export PDF complaint reports.
          </p>
        </div>
        <div class="evidence-header-actions">
          <span class="result-count">
            {{ evidenceState.savedEvidence().length }} saved item(s)
          </span>
          <button
            type="button"
            class="secondary-btn"
            [disabled]="evidenceState.evidenceLoading()"
            (click)="evidenceState.loadEvidence()">
            {{ evidenceState.evidenceLoading() ? 'Refreshing...' : 'Refresh' }}
          </button>
        </div>
      </div>

      @if (evidenceState.evidenceError()) {
        <div class="api-error-banner" role="alert">
          {{ evidenceState.evidenceError() }}
        </div>
      }

      @if (pdfError()) {
        <div class="api-error-banner" role="alert">
          {{ pdfError() }}
        </div>
      }

      @if (exportMessage()) {
        <div class="example-hint" role="status">
          <span>✓</span>
          <p><strong>Export ready:</strong> {{ exportMessage() }}</p>
        </div>
      }

      @if (evidenceState.evidenceLoading() && evidenceState.savedEvidence().length === 0) {
        <div class="scanner-empty-state">
          <span>✳</span>
          <div>
            <strong>Loading saved evidence...</strong>
            <p>Fetching persisted records from the NAZARIX API.</p>
          </div>
        </div>
      } @else if (evidenceState.savedEvidence().length > 0) {
        <form
          class="finding-card mt-3"
          [formGroup]="reportForm"
          (ngSubmit)="downloadPdfReport()"
          novalidate>
          <div class="d-flex justify-content-between align-items-start gap-2 flex-wrap mb-3">
            <div>
              <span class="panel-kicker">PDF REPORT BUILDER</span>
              <h3 class="mt-1 mb-1">Generate Evidence & Complaint PDF Report</h3>
              <p class="mb-0">
                Includes filtered saved evidence, categories, severity, explanations, recommendations, UTC timestamps, and evaluated Decision Clarity Score.
              </p>
            </div>
            <span class="result-count">
              {{ filteredEvidence().length }} item(s) in report scope
            </span>
          </div>

          <div class="row g-3">
            <div class="col-12 col-md-4">
              <label class="field-label mt-0 mb-1" for="reportLanguage">
                REPORT LANGUAGE
              </label>
              <select
                id="reportLanguage"
                class="form-select nazarix-control"
                formControlName="language">
                <option value="en">English (en)</option>
                <option value="hi">Hindi / हिन्दी (hi)</option>
                <option value="bilingual">Bilingual EN + HI (bilingual)</option>
              </select>
            </div>

            <div class="col-12 col-md-4">
              <label class="field-label mt-0 mb-1" for="reportMerchant">
                MERCHANT NAME (OPTIONAL)
              </label>
              <input
                id="reportMerchant"
                type="text"
                class="form-control nazarix-control"
                formControlName="merchantName"
                maxlength="120"
                placeholder="Example: Northstar Electronics" />
              @if (reportForm.controls.merchantName.invalid && reportForm.controls.merchantName.touched) {
                <div class="text-danger small mt-1">
                  Merchant name must not exceed 120 characters.
                </div>
              }
            </div>

            <div class="col-12 col-md-4">
              <label class="field-label mt-0 mb-1" for="reportUrl">
                STOREFRONT URL (OPTIONAL)
              </label>
              <input
                id="reportUrl"
                type="url"
                class="form-control nazarix-control"
                formControlName="pageUrl"
                maxlength="2048"
                placeholder="https://example.com/checkout" />
              @if (reportForm.controls.pageUrl.invalid && reportForm.controls.pageUrl.touched) {
                <div class="text-danger small mt-1">
                  Enter a valid http:// or https:// URL.
                </div>
              }
            </div>

            <div class="col-12">
              <label class="field-label mt-0 mb-1" for="reportTitle">
                COMPLAINT REPORT TITLE (OPTIONAL)
              </label>
              <input
                id="reportTitle"
                type="text"
                class="form-control nazarix-control"
                formControlName="complaintTitle"
                maxlength="160"
                placeholder="Leave blank for localized NAZARIX default title" />
            </div>
          </div>

          @if (latestClarity(); as clarity) {
            <div class="example-hint mt-3">
              <span>◉</span>
              <div class="w-100">
                <label class="d-flex align-items-center gap-2 small mb-1" for="includeClarityCheck">
                  <input
                    id="includeClarityCheck"
                    type="checkbox"
                    formControlName="includeClarityScore" />
                  <strong>
                    Include evaluated Decision Clarity Score ({{ clarity.response.merchantName }}:
                    {{ clarity.response.decisionClarityScore }}/{{ clarity.response.maxPossibleScore }} ·
                    {{ clarity.response.verifiedCoveragePercent }}% verified)
                  </strong>
                </label>
                <p class="mb-0">
                  Server will recompute this score alongside any matching host evidence when generating the PDF.
                </p>
              </div>
            </div>
          } @else {
            <div class="example-hint mt-3">
              <span>!</span>
              <p>
                <strong>Decision Clarity Score: Not evaluated yet.</strong>
                The PDF will clearly mark Decision Clarity Score as <em>Unevaluated</em> without fabricating a score.
                <a routerLink="/ethical-mirror" class="ms-1 text-info">Open Ethical Mirror →</a>
              </p>
            </div>
          }

          <div class="scanner-actions">
            <button
              type="submit"
              class="primary-btn scan-button"
              [disabled]="reportForm.invalid || generatingPdf() || filteredEvidence().length === 0">
              {{ generatingPdf() ? 'Generating PDF report...' : 'Download PDF Report →' }}
            </button>
          </div>
        </form>

        <div class="evidence-toolbar">
          <div class="d-flex align-items-center gap-2 flex-wrap">
            <select
              aria-label="Filter evidence by review status"
              class="form-select nazarix-control w-auto"
              [value]="statusFilter()"
              (change)="statusFilter.set($any($event.target).value)">
              <option value="All">All statuses</option>
              @for (status of evidenceState.reviewStatuses; track status) {
                <option [value]="status">{{ status }}</option>
              }
            </select>

            <select
              aria-label="Filter evidence by severity"
              class="form-select nazarix-control w-auto"
              [value]="severityFilter()"
              (change)="severityFilter.set($any($event.target).value)">
              <option value="All">All severities</option>
              <option value="High">High</option>
              <option value="Medium">Medium</option>
              <option value="Low">Low</option>
            </select>
          </div>

          <div class="d-flex gap-2 flex-wrap">
            <button
              type="button"
              class="secondary-btn"
              (click)="downloadComplaintBrief()">
              Export complaint brief (.txt)
            </button>
            <button
              type="button"
              class="secondary-btn"
              (click)="downloadEvidenceJson()">
              Export JSON
            </button>
            <button
              type="button"
              class="secondary-btn"
              [disabled]="evidenceState.clearingEvidence()"
              (click)="evidenceState.clearEvidence()">
              {{ evidenceState.clearingEvidence() ? 'Clearing...' : 'Clear collection' }}
            </button>
          </div>
        </div>

        @if (filteredEvidence().length === 0) {
          <div class="scanner-empty-state">
            <span>▤</span>
            <div>
              <strong>No evidence matches the current filters</strong>
              <p>Reset the status or severity filter above to inspect your saved findings.</p>
            </div>
          </div>
        } @else {
          @for (item of filteredEvidence(); track item.id) {
            <article class="finding-card">
              <div class="finding-top">
                <div>
                  <span class="finding-label">SAVED EVIDENCE</span>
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

              <div class="finding-metadata">
                <div>
                  <span>EVIDENCE ID</span>
                  <strong>{{ item.evidenceId }}</strong>
                </div>
                <div>
                  <span>DETECTION RULE</span>
                  <strong>{{ item.ruleId }}</strong>
                </div>
                <div>
                  <span>SOURCE CHARACTERS</span>
                  <strong>{{ item.sourceStart }}–{{ item.sourceEnd }}</strong>
                </div>
              </div>

              <div class="evidence-box">
                <span>DETECTED PHRASE</span>
                <strong>“{{ item.evidence }}”</strong>
              </div>

              @if (item.context) {
                <div class="evidence-context">
                  <span>SOURCE CONTEXT</span>
                  <p>{{ item.context }}</p>
                </div>
              }

              <p>{{ item.explanation }}</p>

              <div class="recommendation">
                <strong>What you can do:</strong>
                {{ item.recommendation }}
              </div>

              <div class="evidence-actions evidence-studio-actions">
                <label class="review-select-label">
                  <span>REVIEW STATUS</span>
                  <select
                    aria-label="Review status"
                    class="form-select nazarix-control w-auto"
                    [value]="item.reviewStatus"
                    [disabled]="evidenceState.isUpdating(item.id)"
                    (change)="onStatusChange(item.id, $any($event.target).value)">
                    @for (status of evidenceState.reviewStatuses; track status) {
                      <option [value]="status">{{ status }}</option>
                    }
                  </select>
                </label>

                <button
                  type="button"
                  class="secondary-btn"
                  [disabled]="evidenceState.isUpdating(item.id)"
                  (click)="evidenceState.removeFromEvidence(item)">
                  {{ evidenceState.isUpdating(item.id) ? 'Updating...' : 'Remove from collection' }}
                </button>
              </div>
            </article>
          }
        }
      } @else {
        <div class="empty-results">
          <span>▤</span>
          <h3>Your evidence collection is empty</h3>
          <p>
            Run Smart Scanner or Visual Truth Lens and select Add to Evidence on findings
            you want to review here.
          </p>
          <button
            type="button"
            class="primary-btn"
            (click)="goToScanner()">
            Open Smart Scanner →
          </button>
        </div>
      }

      <div class="integrity-note">
        <span>✳</span>
        <p>
          <strong>Evidence integrity:</strong>
          These are rule-generated signals from submitted text,
          not independently verified proof of wrongdoing.
        </p>
      </div>
    </section>
  `
})
export class EvidenceStudioComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly evidenceApi = inject(EvidenceApiService);
  private readonly mirrorApi = inject(EthicalMirrorApiService);
  readonly evidenceState = inject(EvidenceStateService);

  readonly statusFilter = signal<'All' | ReviewStatus>('All');
  readonly severityFilter = signal<'All' | 'High' | 'Medium' | 'Low'>('All');
  readonly generatingPdf = signal(false);
  readonly pdfError = signal<string | null>(null);
  readonly exportMessage = signal<string | null>(null);

  readonly latestClarity = this.mirrorApi.latestAssessment;

  readonly reportForm = this.fb.nonNullable.group({
    language: ['en' as ReportLanguage, [Validators.required]],
    merchantName: ['', [Validators.maxLength(120)]],
    pageUrl: ['', [optionalHttpUrlValidator, Validators.maxLength(2048)]],
    complaintTitle: ['', [Validators.maxLength(160)]],
    includeClarityScore: [true]
  });

  readonly filteredEvidence = computed(() => {
    const status = this.statusFilter();
    const severity = this.severityFilter();

    return this.evidenceState.savedEvidence().filter(item => {
      const statusOk = status === 'All' || item.reviewStatus === status;
      const severityOk = severity === 'All' || item.severity === severity;
      return statusOk && severityOk;
    });
  });

  ngOnInit(): void {
    this.evidenceState.loadEvidence();

    const clarity = this.latestClarity();
    if (clarity) {
      this.reportForm.patchValue({
        merchantName: clarity.response.merchantName,
        pageUrl: clarity.response.pageUrl ?? ''
      });
    }
  }

  onStatusChange(itemId: string, status: ReviewStatus): void {
    const item = this.evidenceState.savedEvidence().find(e => e.id === itemId);
    if (item) {
      this.evidenceState.updateReviewStatus(item, status);
    }
  }

  downloadPdfReport(): void {
    const matching = this.filteredEvidence();
    if (this.reportForm.invalid || this.generatingPdf() || matching.length === 0) {
      this.reportForm.markAllAsTouched();
      return;
    }

    this.generatingPdf.set(true);
    this.pdfError.set(null);
    this.exportMessage.set(null);

    const raw = this.reportForm.getRawValue();
    const clarity = this.latestClarity();
    const statusFilter = this.statusFilter();
    const severityFilter = this.severityFilter();

    this.evidenceApi
      .downloadPdfReport({
        language: raw.language,
        reviewStatusFilter: statusFilter === 'All' ? null : statusFilter,
        severityFilter: severityFilter === 'All' ? null : severityFilter,
        complaintTitle: raw.complaintTitle.trim() || null,
        merchantName: raw.merchantName.trim() || null,
        pageUrl: raw.pageUrl.trim() || null,
        clarityAssessment: raw.includeClarityScore && clarity ? clarity.request : null
      })
      .subscribe({
        next: blob => {
          const fileName = `nazarix-evidence-report-${raw.language}.pdf`;
          this.triggerBlobDownload(blob, fileName);
          this.generatingPdf.set(false);
          this.exportMessage.set(
            `Downloaded PDF report (${fileName}, ${matching.length} record(s)).`
          );
        },
        error: async err => {
          const message = await extractBlobErrorMessage(
            err,
            'Could not generate evidence PDF report.'
          );
          this.pdfError.set(message);
          this.generatingPdf.set(false);
        }
      });
  }

  buildComplaintBriefText(items: SavedEvidenceItem[]): string {
    const lines: string[] = [
      'NAZARIX EVIDENCE & COMPLAINT BRIEF',
      `Generated (UTC): ${new Date().toISOString()}`,
      `Included Records: ${items.length}`,
      'Note: Records below are rule-matched indicators requiring human verification; not legal verdicts.',
      ''
    ];

    items.forEach((item, index) => {
      lines.push(
        `[${index + 1}] ${item.category} (${item.severity} attention · ${item.reviewStatus})`,
        `Rule ID: ${item.ruleId} | Evidence ID: ${item.evidenceId}`,
        `Source URL: ${item.pageUrl ?? 'Not provided'}`,
        `Captured Phrase: "${item.evidence}"`,
        `Context: ${item.context || 'Not provided'}`,
        `Explanation: ${item.explanation}`,
        `Recommended Action: ${item.recommendation}`,
        ''
      );
    });

    return lines.join('\n');
  }

  downloadComplaintBrief(): void {
    const items = this.filteredEvidence();
    const content = this.buildComplaintBriefText(items);
    this.triggerDownload(content, 'nazarix-complaint-brief.txt', 'text/plain;charset=utf-8');
    this.exportMessage.set(`Prepared complaint brief (${items.length} record(s)).`);
  }

  downloadEvidenceJson(): void {
    const items = this.filteredEvidence();
    const payload = JSON.stringify(
      {
        exportedAtUtc: new Date().toISOString(),
        disclaimer:
          'Rule-generated signals from submitted text, not independently verified proof of wrongdoing.',
        totalRecords: items.length,
        records: items
      },
      null,
      2
    );
    this.triggerDownload(payload, 'nazarix-evidence-export.json', 'application/json');
    this.exportMessage.set(`Prepared JSON export (${items.length} record(s)).`);
  }

  goToScanner(): void {
    void this.router.navigate(['/scanner']);
  }

  private triggerDownload(content: string, fileName: string, mimeType: string): void {
    if (typeof Blob === 'undefined') {
      return;
    }

    this.triggerBlobDownload(new Blob([content], { type: mimeType }), fileName);
  }

  private triggerBlobDownload(blob: Blob, fileName: string): void {
    if (typeof URL.createObjectURL !== 'function') {
      return;
    }

    try {
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = fileName;
      link.click();
      if (typeof URL.revokeObjectURL === 'function') {
        URL.revokeObjectURL(url);
      }
    } catch {
      // Ignore object URL failures in headless test environments.
    }
  }
}
