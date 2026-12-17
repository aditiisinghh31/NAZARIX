import { Component, OnInit, inject, signal } from '@angular/core';
import {
  FormArray,
  FormBuilder,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { extractApiErrorMessage } from '../../interceptors/error.interceptor';
import {
  CriterionStatus,
  EthicalCriterionDefinition,
  EthicalMirrorApiService,
  EthicalMirrorAssessmentResponse
} from '../../services/ethical-mirror-api.service';
import { optionalHttpUrlValidator } from '../../utils/url-validator';
import { CapabilitiesPanelComponent } from '../shared/capabilities-panel.component';

type CriterionFormGroup = FormGroup<{
  criterionId: FormControl<string>;
  label: FormControl<string>;
  description: FormControl<string>;
  weight: FormControl<number>;
  status: FormControl<CriterionStatus>;
  evidenceNote: FormControl<string>;
}>;

const DEFAULT_CRITERIA: readonly EthicalCriterionDefinition[] = [
  {
    criterionId: 'PRICE-DISCLOSURE',
    label: 'Upfront Total Price Disclosure',
    description:
      'All mandatory taxes, service charges, and delivery costs are shown before the final checkout step.',
    weight: 25
  },
  {
    criterionId: 'CANCEL-CLARITY',
    label: 'Clear Cancellation & Renewal Terms',
    description:
      'Subscription cadence, renewal price, and a straightforward cancellation method are visibly disclosed.',
    weight: 20
  },
  {
    criterionId: 'SYMMETRIC-CHOICE',
    label: 'Symmetric Accept & Decline Choices',
    description:
      'Opt-out buttons use neutral wording and comparable visual prominence rather than confirm-shaming.',
    weight: 20
  },
  {
    criterionId: 'URGENCY-VERIFIABILITY',
    label: 'Verifiable Urgency & Stock Claims',
    description:
      'Countdown timers and low-stock badges reflect observable terms rather than artificial pressure.',
    weight: 15
  },
  {
    criterionId: 'SOCIAL-PROOF-CONTEXT',
    label: 'Attributed Social Proof & Reviews',
    description: 'Viewer counts or purchase badges disclose timeframe and sample scope.',
    weight: 10
  },
  {
    criterionId: 'OPT-IN-ADDONS',
    label: 'Opt-In Only Extras & Add-Ons',
    description:
      'Warranties, protection plans, and shipping add-ons require explicit user selection.',
    weight: 10
  }
];

@Component({
  selector: 'app-ethical-mirror',
  standalone: true,
  imports: [ReactiveFormsModule, CapabilitiesPanelComponent],
  template: `
    <div class="welcome-row">
      <div>
        <h1>Ethical Mirror<span class="heading-period">.</span></h1>
        <p class="subtitle">
          Assess merchant transparency against evidence-backed criteria to calculate a Decision Clarity Score.
        </p>
      </div>
      <div class="date-chip">DECISION CLARITY <span>·</span> WEIGHTED RUBRIC</div>
    </div>

    <div class="scanner-panel">
      <div class="panel-heading mb-4">
        <div>
          <span class="panel-kicker">MERCHANT TRANSPARENCY WORKSHEET</span>
          <h2>Evidence-backed clarity assessment</h2>
          <p>
            Record only what you directly observed. Unverified items are tracked honestly without fabricating compliance credit.
          </p>
        </div>
        <span class="scanner-icon">◉</span>
      </div>

      <form [formGroup]="form" (ngSubmit)="assess()" novalidate>
        <div class="row g-3">
          <div class="col-12 col-md-6">
            <label class="field-label mt-0" for="merchantName">
              MERCHANT OR STOREFRONT NAME
            </label>
            <input
              id="merchantName"
              type="text"
              class="form-control nazarix-control url-input"
              formControlName="merchantName"
              maxlength="120"
              placeholder="Example: Northstar Electronics" />
            @if (form.controls.merchantName.invalid && form.controls.merchantName.touched) {
              <div class="text-danger small mt-1">
                Enter a merchant name (at least 2 characters).
              </div>
            }
          </div>

          <div class="col-12 col-md-6">
            <label class="field-label mt-0" for="merchantPageUrl">
              STOREFRONT URL (OPTIONAL · CROSS-REFERENCES SAVED EVIDENCE)
            </label>
            <input
              id="merchantPageUrl"
              type="url"
              class="form-control nazarix-control url-input"
              formControlName="pageUrl"
              maxlength="2048"
              placeholder="https://example.com/checkout" />
            @if (form.controls.pageUrl.invalid && form.controls.pageUrl.touched) {
              <div class="text-danger small mt-1">
                Enter a valid http:// or https:// URL.
              </div>
            }
          </div>
        </div>

        <div class="mt-4">
          <span class="panel-kicker">TRANSPARENCY CRITERIA (TOTAL WEIGHT: 100 PTS)</span>
          <div class="row g-3 mt-1">
            @for (group of criteriaControls.controls; track group; let i = $index) {
              <div class="col-12 col-lg-6">
                <div class="finding-card h-100 mt-0">
                  <div class="d-flex justify-content-between align-items-start gap-2">
                    <div>
                      <span class="finding-label">{{ group.controls.criterionId.value }}</span>
                      <h3>{{ group.controls.label.value }}</h3>
                    </div>
                    <span class="result-count">{{ group.controls.weight.value }} pts</span>
                  </div>
                  <p class="mt-2 mb-3">{{ group.controls.description.value }}</p>

                  <label class="field-label mt-0 mb-1" [for]="'status-' + i">
                    OBSERVED EVIDENCE STATUS
                  </label>
                  <select
                    [id]="'status-' + i"
                    class="form-select nazarix-control mb-2"
                    [formControl]="group.controls.status">
                    @for (opt of statusOptions; track opt.value) {
                      <option [value]="opt.value">{{ opt.label }}</option>
                    }
                  </select>

                  <label class="field-label mt-2 mb-1" [for]="'note-' + i">
                    EVIDENCE NOTE (OPTIONAL)
                  </label>
                  <input
                    [id]="'note-' + i"
                    type="text"
                    class="form-control nazarix-control"
                    [formControl]="group.controls.evidenceNote"
                    maxlength="500"
                    placeholder="What you observed on the page..." />
                </div>
              </div>
            }
          </div>
        </div>

        <div class="scanner-actions">
          <button
            type="submit"
            class="primary-btn scan-button"
            [disabled]="form.invalid || loading()">
            {{ loading() ? 'Calculating clarity...' : 'Calculate Decision Clarity Score →' }}
          </button>
          <button type="button" class="secondary-btn" (click)="reset()">
            Reset criteria
          </button>
        </div>

        @if (errorMessage()) {
          <div class="api-error-banner" role="alert">
            {{ errorMessage() }}
          </div>
        }
      </form>

      @if (result(); as report) {
        <section class="results-section mt-4" aria-live="polite">
          <div class="results-heading">
            <div>
              <span class="panel-kicker">ETHICAL MIRROR SCORECARD</span>
              <h2>{{ report.merchantName }} — {{ report.clarityBand }}</h2>
              <p>{{ report.summary }}</p>
            </div>
            <span
              class="severity"
              [class.low]="report.clarityBand === 'High Clarity'"
              [class.medium]="report.clarityBand === 'Mixed Transparency'"
              [class.high]="report.clarityBand === 'Low Clarity'">
              {{ report.clarityBand }}
            </span>
          </div>

          <div class="row g-3 mt-2">
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Decision Clarity Score</span>
                <strong>{{ report.decisionClarityScore }} / {{ report.maxPossibleScore }}</strong>
                <small>{{ report.clarityBand }}</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Criteria Verified</span>
                <strong>{{ report.verifiedCoveragePercent }}%</strong>
                <small>Unverified criteria earn 0 credit</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Linked Host Evidence</span>
                <strong>{{ report.linkedEvidenceCount }}</strong>
                <small>From your Evidence Studio</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Open High-Risk Matches</span>
                <strong>{{ report.activeHighSeverityEvidenceCount }}</strong>
                <small>Unreviewed host findings</small>
              </div>
            </div>
          </div>

          <div class="mt-3">
            <span class="panel-kicker">CRITERIA BREAKDOWN</span>
            @for (item of report.criteriaBreakdown; track item.criterionId) {
              <div class="finding-card">
                <div class="finding-top">
                  <div>
                    <span class="finding-label">{{ item.criterionId }}</span>
                    <h3>{{ item.label }}</h3>
                  </div>
                  <span class="result-count">
                    {{ item.earnedPoints }} / {{ item.weight }} pts · {{ item.status }}
                  </span>
                </div>
                <p class="mt-2 mb-1">{{ item.rationale }}</p>
                @if (item.evidenceNote) {
                  <div class="recommendation">
                    <strong>Recorded note:</strong> {{ item.evidenceNote }}
                  </div>
                }
              </div>
            }
          </div>

          @if (report.priorityActions.length > 0) {
            <div class="evidence-context mt-3">
              <span>PRIORITY ACTIONS</span>
              <ul class="mb-0 ps-3 small">
                @for (action of report.priorityActions; track action) {
                  <li class="mb-1">{{ action }}</li>
                }
              </ul>
            </div>
          }

          <app-capabilities-panel
            [capabilities]="report.capabilities"
            title="Ethical Mirror capabilities" />

          <div class="integrity-note">
            <span>✳</span>
            <p>
              <strong>Assessment scope:</strong>
              {{ report.disclaimer }}
            </p>
          </div>
        </section>
      }
    </div>
  `
})
export class EthicalMirrorComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly mirrorApi = inject(EthicalMirrorApiService);

  readonly statusOptions: ReadonlyArray<{ value: CriterionStatus; label: string }> = [
    { value: 'Unverified', label: 'Unverified (not checked yet)' },
    { value: 'Observed', label: 'Observed (clear & transparent)' },
    { value: 'Unclear', label: 'Unclear (partial or ambiguous)' },
    { value: 'ViolationObserved', label: 'Violation Observed (hidden fee / pressure)' }
  ];

  readonly form = this.fb.group({
    merchantName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(120)]],
    pageUrl: ['', [optionalHttpUrlValidator, Validators.maxLength(2048)]],
    criteria: this.fb.array<CriterionFormGroup>(
      DEFAULT_CRITERIA.map(item => this.createCriterionGroup(item))
    )
  });

  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly result = signal<EthicalMirrorAssessmentResponse | null>(null);

  get criteriaControls(): FormArray<CriterionFormGroup> {
    return this.form.controls.criteria;
  }

  ngOnInit(): void {
    this.mirrorApi.getCriteria().subscribe({
      next: definitions => {
        if (definitions.length > 0) {
          this.syncDefinitions(definitions);
        }
      },
      error: () => {
        // Default rubric definitions remain active without failing initial view rendering.
      }
    });
  }

  assess(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);

    const rawUrl = this.form.controls.pageUrl.value?.trim();
    const payload = {
      merchantName: (this.form.controls.merchantName.value ?? '').trim(),
      pageUrl: rawUrl ? rawUrl : null,
      criteria: this.criteriaControls.controls.map(group => ({
        criterionId: group.controls.criterionId.value,
        status: group.controls.status.value,
        evidenceNote: group.controls.evidenceNote.value.trim() || null
      }))
    };

    this.mirrorApi
      .assess(payload)
      .subscribe({
        next: response => {
          this.mirrorApi.recordSessionAssessment(payload, response);
          this.result.set(response);
          this.loading.set(false);
        },
        error: err => {
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Could not complete Ethical Mirror assessment.')
          );
          this.loading.set(false);
        }
      });
  }

  reset(): void {
    this.result.set(null);
    this.errorMessage.set(null);
    this.form.controls.merchantName.reset('');
    this.form.controls.pageUrl.reset('');
    for (const group of this.criteriaControls.controls) {
      group.controls.status.setValue('Unverified');
      group.controls.evidenceNote.setValue('');
    }
  }

  private syncDefinitions(definitions: EthicalCriterionDefinition[]): void {
    const existingById = new Map(
      this.criteriaControls.controls.map(g => [g.controls.criterionId.value, g])
    );

    const sameIdsInOrder =
      definitions.length === this.criteriaControls.length &&
      definitions.every((d, idx) => this.criteriaControls.at(idx).controls.criterionId.value === d.criterionId);

    if (sameIdsInOrder) {
      definitions.forEach((def, idx) => {
        const group = this.criteriaControls.at(idx);
        group.controls.label.setValue(def.label);
        group.controls.description.setValue(def.description);
        group.controls.weight.setValue(def.weight);
      });
      return;
    }

    this.criteriaControls.clear();
    for (const def of definitions) {
      const existing = existingById.get(def.criterionId);
      if (existing) {
        existing.controls.label.setValue(def.label);
        existing.controls.description.setValue(def.description);
        existing.controls.weight.setValue(def.weight);
        this.criteriaControls.push(existing);
      } else {
        this.criteriaControls.push(this.createCriterionGroup(def));
      }
    }
  }

  private createCriterionGroup(item: EthicalCriterionDefinition): CriterionFormGroup {
    return this.fb.nonNullable.group({
      criterionId: [item.criterionId],
      label: [item.label],
      description: [item.description],
      weight: [item.weight],
      status: ['Unverified' as CriterionStatus],
      evidenceNote: ['', [Validators.maxLength(500)]]
    });
  }
}
