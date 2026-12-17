import { Component, computed, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators
} from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { EvidenceStateService } from '../../services/evidence-state.service';
import { Finding, ScannerService } from '../../services/scanner.service';
import { FindingCardComponent } from '../shared/finding-card.component';

function optionalHttpUrlValidator(control: AbstractControl): ValidationErrors | null {
  const value = (control.value as string | null | undefined)?.trim();
  if (!value) {
    return null;
  }

  try {
    const parsed = new URL(value);
    if (parsed.protocol === 'http:' || parsed.protocol === 'https:') {
      return null;
    }
  } catch {
    // Fall through to validation error.
  }

  return { invalidUrl: true };
}

@Component({
  selector: 'app-smart-scanner',
  standalone: true,
  imports: [ReactiveFormsModule, FindingCardComponent],
  template: `
    <div class="welcome-row">
      <div>
        <h1>Smart Scanner<span class="heading-period">.</span></h1>
        <p class="subtitle">
          Understand the signals behind a shopping page before you buy.
        </p>
      </div>
      <div class="date-chip">CORE FEATURE <span>·</span> RULE-BASED DEMO</div>
    </div>

    <div class="scanner-layout">
      <form class="scanner-panel" [formGroup]="form" (ngSubmit)="scan()" novalidate>
        <div class="panel-heading">
          <div>
            <span class="panel-kicker">STEP 01 · INPUT</span>
            <h2>Paste shopping page text</h2>
            <p>Copy text from a product page, offer or checkout screen.</p>
          </div>
          <span class="scanner-icon">⌕</span>
        </div>

        <label class="field-label" for="shoppingPageUrl">
          SHOPPING PAGE URL (OPTIONAL)
        </label>

        <input
          id="shoppingPageUrl"
          type="url"
          class="form-control nazarix-control url-input"
          formControlName="pageUrl"
          maxlength="2048"
          placeholder="https://example.com/product" />

        @if (form.controls.pageUrl.invalid && form.controls.pageUrl.touched) {
          <div class="text-danger small mt-1">
            Enter a valid http:// or https:// URL.
          </div>
        }

        <label class="field-label" for="shoppingText">
          SHOPPING PAGE CONTENT
        </label>

        <textarea
          id="shoppingText"
          class="form-control nazarix-control"
          formControlName="scanText"
          maxlength="5000"
          placeholder="Example: Only 2 items left! Buy in the next 10 minutes. A convenience fee will be added at checkout..."
          rows="9"></textarea>

        <div class="input-meta">
          <span>Up to 5,000 characters</span>
          <span>{{ scanTextLength() }} / 5000</span>
        </div>

        <div class="example-hint">
          <span>✳</span>
          <p>
            <strong>Tip:</strong>
            Include product claims, prices, delivery charges, offer messages
            and checkout terms for a more useful assessment.
          </p>
        </div>

        <div class="scanner-actions">
          <button
            type="submit"
            class="primary-btn scan-button"
            [disabled]="!canScan()">
            Analyse shopping text <span>→</span>
          </button>
          <button type="button" class="secondary-btn" (click)="clearScan()">
            Clear text
          </button>
        </div>
      </form>

      <aside class="scanner-info">
        <span class="panel-kicker">WHAT NAZARIX CHECKS</span>
        <h3>Signals worth a closer look.</h3>
        <p>
          The initial scanner checks text for selected patterns.
          A match is a signal to investigate, not proof of manipulation.
        </p>

        <div class="check-item">
          <span>◷</span>
          <div>
            <strong>Urgency pressure</strong>
            <small>Countdowns and time-limited claims</small>
          </div>
        </div>

        <div class="check-item">
          <span>◇</span>
          <div>
            <strong>Scarcity pressure</strong>
            <small>Low-stock and availability messages</small>
          </div>
        </div>

        <div class="check-item">
          <span>◎</span>
          <div>
            <strong>Social proof</strong>
            <small>Popularity and shopper activity claims</small>
          </div>
        </div>

        <div class="check-item">
          <span>₹</span>
          <div>
            <strong>Additional charges</strong>
            <small>Fees and checkout cost signals</small>
          </div>
        </div>

        <div class="check-item">
          <span>↻</span>
          <div>
            <strong>Recurring payments</strong>
            <small>Renewals and subscription conditions</small>
          </div>
        </div>

        <div class="check-item">
          <span>!</span>
          <div>
            <strong>Choice wording</strong>
            <small>Potentially pressuring opt-out language</small>
          </div>
        </div>
      </aside>
    </div>

    @if (hasScanned()) {
      <section class="results-section" aria-live="polite">
        <div class="results-heading">
          <div>
            <span class="panel-kicker">STEP 02 · ASSESSMENT</span>
            <h2>What we found</h2>
            <p>Review each signal and the text that triggered it.</p>
          </div>
          <span class="result-count">
            {{ findings().length }} potential signal(s)
          </span>
        </div>

        <div class="metric-grid">
          <div class="metric-card">
            <span>Potential signals</span>
            <strong>{{ findings().length }}</strong>
            <small>Rule matches in submitted text</small>
          </div>

          <div class="metric-card">
            <span>Rule categories checked</span>
            <strong>{{ coverage() }}</strong>
            <small>Six initial detection categories</small>
          </div>

          <div class="metric-card">
            <span>Evidence confidence</span>
            <strong>{{ confidence() }}</strong>
            <small>Requires further validation</small>
          </div>
        </div>

        <div class="severity-summary">
          <span class="severity high">High: {{ highCount() }}</span>
          <span class="severity medium">Medium: {{ mediumCount() }}</span>
          <span class="severity low">Low: {{ lowCount() }}</span>
        </div>

        @if (evidenceState.saveError()) {
          <div class="api-error-banner" role="alert">
            {{ evidenceState.saveError() }}
          </div>
        }

        @if (findings().length > 0) {
          @for (finding of findings(); track finding.evidenceId + '-' + $index) {
            <app-finding-card
              [finding]="finding"
              [saved]="evidenceState.isSaved(finding, normalizedPageUrl())"
              [saving]="evidenceState.isSaving(finding, normalizedPageUrl())"
              [authenticated]="auth.isAuthenticated()"
              (saveRequested)="handleSaveRequested($event)" />
          }
        } @else {
          <div class="empty-results">
            <span>✓</span>
            <h3>No matching signals found</h3>
            <p>
              The current rule set did not find a match in the submitted text.
              This does not guarantee that the page is free from dark patterns.
            </p>
          </div>
        }

        <div class="integrity-note">
          <span>✳</span>
          <p>
            <strong>Important:</strong>
            This is a preliminary text-based assessment. It does not verify
            whether a claim is true, inspect the full website or establish wrongdoing.
          </p>
        </div>
      </section>
    } @else {
      <div class="scanner-empty-state">
        <span>✳</span>
        <div>
          <strong>Your analysis will appear here.</strong>
          <p>
            Paste some shopping text and select Analyse shopping text to begin.
          </p>
        </div>
      </div>
    }
  `
})
export class SmartScannerComponent {
  private readonly fb = inject(FormBuilder);
  private readonly scanner = inject(ScannerService);
  private readonly router = inject(Router);
  readonly evidenceState = inject(EvidenceStateService);
  readonly auth = inject(AuthService);

  readonly form = this.fb.nonNullable.group({
    pageUrl: ['', [optionalHttpUrlValidator, Validators.maxLength(2048)]],
    scanText: ['', [Validators.required, Validators.maxLength(5000)]]
  });

  readonly findings = signal<Finding[]>([]);
  readonly hasScanned = signal(false);

  readonly coverage = computed(() => (this.hasScanned() ? '6 / 6' : '—'));
  readonly confidence = computed(() => (this.hasScanned() ? 'Not calibrated' : '—'));
  readonly highCount = computed(() => this.findings().filter(i => i.severity === 'High').length);
  readonly mediumCount = computed(() => this.findings().filter(i => i.severity === 'Medium').length);
  readonly lowCount = computed(() => this.findings().filter(i => i.severity === 'Low').length);

  scanTextLength(): number {
    return this.form.controls.scanText.value.length;
  }

  canScan(): boolean {
    return this.form.controls.scanText.value.trim().length > 0 && this.form.controls.pageUrl.valid;
  }

  normalizedPageUrl(): string | null {
    return this.form.controls.pageUrl.value.trim() || null;
  }

  scan(): void {
    const source = this.form.controls.scanText.value;
    this.evidenceState.saveError.set(null);

    if (!source.trim() || this.form.controls.pageUrl.invalid) {
      this.hasScanned.set(false);
      this.findings.set([]);
      return;
    }

    this.findings.set(this.scanner.scan(source));
    this.hasScanned.set(true);
  }

  clearScan(): void {
    this.form.controls.scanText.setValue('');
    this.findings.set([]);
    this.hasScanned.set(false);
    this.evidenceState.saveError.set(null);
  }

  handleSaveRequested(finding: Finding): void {
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login'], {
        queryParams: { returnUrl: '/evidence' }
      });
      return;
    }

    this.evidenceState.addToEvidence(finding, this.normalizedPageUrl());
  }
}
