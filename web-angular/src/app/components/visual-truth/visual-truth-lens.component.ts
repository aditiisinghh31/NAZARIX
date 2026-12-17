import { DecimalPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { extractApiErrorMessage } from '../../interceptors/error.interceptor';
import { AuthService } from '../../services/auth.service';
import { EvidenceStateService } from '../../services/evidence-state.service';
import { Finding } from '../../services/scanner.service';
import {
  VisualTruthAnalysisResponse,
  VisualTruthApiService
} from '../../services/visual-truth-api.service';
import { optionalHttpUrlValidator } from '../../utils/url-validator';
import { CapabilitiesPanelComponent } from '../shared/capabilities-panel.component';
import { FindingCardComponent } from '../shared/finding-card.component';

const ALLOWED_MIME_TYPES = new Set(['image/png', 'image/jpeg', 'image/webp']);
const MAX_UPLOAD_BYTES = 5 * 1024 * 1024;

@Component({
  selector: 'app-visual-truth-lens',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    DecimalPipe,
    FindingCardComponent,
    CapabilitiesPanelComponent
  ],
  template: `
    <div class="welcome-row">
      <div>
        <h1>Visual Truth Lens<span class="heading-period">.</span></h1>
        <p class="subtitle">
          Validate visual screenshot files, inspect container metadata, and evaluate banner claims without fabricated AI verdicts.
        </p>
      </div>
      <div class="date-chip">VISUAL EVIDENCE <span>·</span> BINARY + RULE CHECK</div>
    </div>

    <div class="scanner-layout">
      <form class="scanner-panel" [formGroup]="form" (ngSubmit)="analyze()" novalidate>
        <div class="panel-heading">
          <div>
            <span class="panel-kicker">STEP 01 · UPLOAD & VALIDATE</span>
            <h2>Inspect visual evidence</h2>
            <p>
              Upload a PNG, JPEG, or WEBP capture (up to 5 MB). Optional visible text is checked against NAZARIX dark-pattern rules.
            </p>
          </div>
          <span class="scanner-icon">◎</span>
        </div>

        <label class="field-label" for="visualEvidenceFile">
          SCREENSHOT OR BANNER IMAGE (PNG / JPEG / WEBP · MAX 5 MB)
        </label>
        <input
          id="visualEvidenceFile"
          type="file"
          accept="image/png,image/jpeg,image/webp"
          class="form-control nazarix-control"
          (change)="onFileSelected($event)" />

        @if (fileValidationError()) {
          <div class="text-danger small mt-2" role="alert">
            {{ fileValidationError() }}
          </div>
        }

        @if (selectedFile(); as file) {
          <div class="mt-3 p-3 rounded border border-secondary-subtle bg-dark-subtle">
            <div class="d-flex justify-content-between align-items-center gap-2 flex-wrap mb-2">
              <strong class="small">{{ file.name }}</strong>
              <span class="result-count">
                {{ file.type || 'image' }} · {{ (file.size / 1024) | number:'1.1-1' }} KB
              </span>
            </div>
            @if (previewUrl(); as src) {
              <img
                [src]="src"
                alt="Selected visual evidence preview"
                class="img-fluid rounded border border-secondary"
                style="max-height: 220px; object-fit: contain;" />
            }
          </div>
        }

        <label class="field-label" for="visualPageUrl">
          SOURCE PAGE URL (OPTIONAL)
        </label>
        <input
          id="visualPageUrl"
          type="url"
          class="form-control nazarix-control url-input"
          formControlName="pageUrl"
          maxlength="2048"
          placeholder="https://example.com/offer" />
        @if (form.controls.pageUrl.invalid && form.controls.pageUrl.touched) {
          <div class="text-danger small mt-1">
            Enter a valid http:// or https:// URL.
          </div>
        }

        <label class="field-label" for="promotionalText">
          VISIBLE PROMOTIONAL CLAIM OR CAPTION TEXT (OPTIONAL — COMBINED WITH OCR WHEN AVAILABLE)
        </label>
        <textarea
          id="promotionalText"
          class="form-control nazarix-control"
          formControlName="promotionalText"
          rows="5"
          maxlength="5000"
          placeholder="Optional: paste visible text shown in the screenshot (e.g., Only 2 items left! Offer ends in 5 minutes.)"></textarea>

        <div class="example-hint">
          <span>ℹ</span>
          <p>
            <strong>OCR & Verification Note:</strong>
            When Tesseract OCR (English/Hindi) is available on the host (e.g. Docker container), screenshot text is extracted automatically and combined with any caption above. Vision-AI pixel tampering remains disabled.
          </p>
        </div>

        <div class="scanner-actions">
          <button
            type="submit"
            class="primary-btn scan-button"
            [disabled]="!canSubmit()">
            {{ loading() ? 'Validating & analysing...' : 'Validate & analyse evidence →' }}
          </button>
          <button type="button" class="secondary-btn" (click)="reset()">
            Clear upload
          </button>
        </div>

        @if (errorMessage()) {
          <div class="api-error-banner" role="alert">
            {{ errorMessage() }}
          </div>
        }
      </form>

      <aside>
        <div class="scanner-info">
          <span class="panel-kicker">VERIFICATION WORKFLOW</span>
          <h3>Evidence integrity checks.</h3>
          <p>
            Every uploaded image goes through strict header verification before any rule evaluation occurs.
          </p>

          <div class="check-item">
            <span>1</span>
            <div>
              <strong>Magic-byte validation</strong>
              <small>Confirms genuine PNG, JPEG, or WEBP binary signatures</small>
            </div>
          </div>

          <div class="check-item">
            <span>2</span>
            <div>
              <strong>SHA-256 & container inspection</strong>
              <small>Extracts dimensions and EXIF/XMP/tEXt metadata presence</small>
            </div>
          </div>

          <div class="check-item">
            <span>3</span>
            <div>
              <strong>Explainable claim signals</strong>
              <small>Matches submitted caption text to saveable Evidence Studio findings</small>
            </div>
          </div>
        </div>

        @if (result(); as report) {
          <app-capabilities-panel
            [capabilities]="report.capabilities"
            title="Visual Truth capabilities" />
        }
      </aside>
    </div>

    @if (result(); as report) {
      <section class="results-section" aria-live="polite">
        <div class="results-heading">
          <div>
            <span class="panel-kicker">VISUAL ANALYSIS REPORT</span>
            <h2>Validated visual evidence summary</h2>
            <p>{{ report.disclaimer }}</p>
          </div>
          <span class="result-count">
            {{ report.findings.length }} finding(s)
          </span>
        </div>

        <div class="row g-3 mt-2">
          <div class="col-12 col-md-3">
            <div class="metric-card h-100">
              <span>Format</span>
              <strong>{{ report.image.detectedFormat }}</strong>
              <small>{{ report.image.contentType }}</small>
            </div>
          </div>
          <div class="col-12 col-md-3">
            <div class="metric-card h-100">
              <span>Dimensions</span>
              <strong>
                @if (report.image.width && report.image.height) {
                  {{ report.image.width }} × {{ report.image.height }}
                } @else {
                  Unreadable
                }
              </strong>
              <small>{{ report.image.fileSizeBytes | number }} bytes</small>
            </div>
          </div>
          <div class="col-12 col-md-3">
            <div class="metric-card h-100">
              <span>Metadata Chunks</span>
              <strong>{{ report.image.hasEmbeddedMetadata ? 'Present' : 'None' }}</strong>
              <small>EXIF / XMP / tEXt header scan</small>
            </div>
          </div>
          <div class="col-12 col-md-3">
            <div class="metric-card h-100">
              <span>SHA-256 Prefix</span>
              <strong style="font-size: 16px;">{{ report.image.sha256.slice(0, 12) }}</strong>
              <small>Integrity digest</small>
            </div>
          </div>
        </div>

        <div class="evidence-context mt-3">
          <span>WORKFLOW OBSERVATIONS</span>
          <ul class="mb-0 ps-3 small">
            @for (note of report.workflowNotes; track note) {
              <li class="mb-1">{{ note }}</li>
            }
          </ul>
        </div>

        @if (report.extractedOcrText) {
          <div class="evidence-context mt-3">
            <span>EXTRACTED SCREENSHOT OCR TEXT (TESSERACT)</span>
            <pre class="mb-0 mt-1 small text-light" style="white-space: pre-wrap;">{{ report.extractedOcrText }}</pre>
          </div>
        }

        @if (evidenceState.saveError()) {
          <div class="api-error-banner" role="alert">
            {{ evidenceState.saveError() }}
          </div>
        }

        @if (report.findings.length > 0) {
          @for (finding of report.findings; track finding.ruleId + ':' + finding.sourceStart) {
            <app-finding-card
              [finding]="finding"
              [saved]="evidenceState.isSaved(finding, normalizedPageUrl())"
              [saving]="evidenceState.isSaving(finding, normalizedPageUrl())"
              [authenticated]="auth.isAuthenticated()"
              (saveRequested)="saveFinding($event)" />
          }
        } @else {
          <div class="empty-results">
            <span>✓</span>
            <h3>Image validated cleanly with 0 automated dark-pattern text matches</h3>
            <p>
              No promotional claim rule fired. Review the visual layout manually for fine print, pre-selected toggles, or deceptive visual hierarchy.
            </p>
          </div>
        }
      </section>
    }
  `
})
export class VisualTruthLensComponent {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly visualTruthApi = inject(VisualTruthApiService);
  readonly auth = inject(AuthService);
  readonly evidenceState = inject(EvidenceStateService);

  readonly form = this.fb.group({
    pageUrl: ['', [optionalHttpUrlValidator, Validators.maxLength(2048)]],
    promotionalText: ['', [Validators.maxLength(5000)]]
  });

  readonly selectedFile = signal<File | null>(null);
  readonly previewUrl = signal<string | null>(null);
  readonly fileValidationError = signal<string | null>(null);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly result = signal<VisualTruthAnalysisResponse | null>(null);

  constructor() {
    this.destroyRef.onDestroy(() => this.revokePreview());
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;

    this.result.set(null);
    this.errorMessage.set(null);
    this.revokePreview();

    if (!file) {
      this.selectedFile.set(null);
      this.fileValidationError.set(null);
      return;
    }

    if (file.size === 0) {
      this.selectedFile.set(null);
      this.fileValidationError.set('Selected file is empty (0 bytes).');
      return;
    }

    if (file.size > MAX_UPLOAD_BYTES) {
      this.selectedFile.set(null);
      this.fileValidationError.set('Image exceeds the 5 MB upload limit.');
      return;
    }

    if (!ALLOWED_MIME_TYPES.has(file.type)) {
      this.selectedFile.set(null);
      this.fileValidationError.set('Unsupported file type. Upload a PNG, JPEG, or WEBP image.');
      return;
    }

    this.fileValidationError.set(null);
    this.selectedFile.set(file);
    if (typeof URL.createObjectURL === 'function') {
      try {
        this.previewUrl.set(URL.createObjectURL(file));
      } catch {
        this.previewUrl.set(null);
      }
    }
  }

  canSubmit(): boolean {
    return (
      this.selectedFile() !== null &&
      this.fileValidationError() === null &&
      this.form.valid &&
      !this.loading()
    );
  }

  normalizedPageUrl(): string | null {
    const raw = this.form.controls.pageUrl.value?.trim();
    return raw ? raw : null;
  }

  analyze(): void {
    const file = this.selectedFile();
    if (!file || this.form.invalid) {
      this.form.markAllAsTouched();
      if (!file && !this.fileValidationError()) {
        this.fileValidationError.set('Select a PNG, JPEG, or WEBP image before analysing.');
      }
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);

    this.visualTruthApi
      .analyze(file, this.normalizedPageUrl(), this.form.controls.promotionalText.value ?? null)
      .subscribe({
        next: response => {
          this.result.set(response);
          this.loading.set(false);
        },
        error: err => {
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Could not complete visual truth analysis.')
          );
          this.loading.set(false);
        }
      });
  }

  saveFinding(finding: Finding): void {
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login']);
      return;
    }

    this.evidenceState.addToEvidence(finding, this.normalizedPageUrl());
  }

  reset(): void {
    this.revokePreview();
    this.selectedFile.set(null);
    this.fileValidationError.set(null);
    this.errorMessage.set(null);
    this.result.set(null);
    this.form.reset({ pageUrl: '', promotionalText: '' });
  }

  private revokePreview(): void {
    const current = this.previewUrl();
    if (current && typeof URL.revokeObjectURL === 'function') {
      URL.revokeObjectURL(current);
    }
    this.previewUrl.set(null);
  }
}
