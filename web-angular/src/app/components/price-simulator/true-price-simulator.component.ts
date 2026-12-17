import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { extractApiErrorMessage } from '../../interceptors/error.interceptor';
import { I18nService } from '../../services/i18n.service';
import {
  PriceAnalysisResult,
  PriceApiService,
  WhatIfSimulationResult
} from '../../services/price-api.service';

@Component({
  selector: 'app-true-price-simulator',
  standalone: true,
  imports: [ReactiveFormsModule, DecimalPipe],
  template: `
    <div class="welcome-row">
      <div>
        <h1>{{ i18n.t('price.title') }}<span class="heading-period">.</span></h1>
        <p class="subtitle">{{ i18n.t('price.subtitle') }}</p>
      </div>
      <div class="date-chip">PRICE INTELLIGENCE <span>·</span> LIVE API</div>
    </div>

    <div class="scanner-panel">
      <div class="panel-heading mb-4">
        <div>
          <span class="panel-kicker">PRICE INTELLIGENCE ENGINE</span>
          <h2>See the real price</h2>
          <p>Uncover hidden fees, checkout markups, or discount shifts.</p>
        </div>
        <span class="scanner-icon">◇</span>
      </div>

      <form [formGroup]="form" (ngSubmit)="analyze()" novalidate>
        <div class="row g-3">
          <div class="col-12 col-md-6">
            <label class="field-label mt-0" for="originalPrice">
              ORIGINAL / ADVERTISED PRICE
            </label>
            <input
              id="originalPrice"
              type="number"
              min="0"
              step="0.01"
              class="form-control nazarix-control url-input"
              formControlName="originalPrice"
              placeholder="Example: 1000" />
            @if (form.controls.originalPrice.invalid && form.controls.originalPrice.touched) {
              <div class="text-danger small mt-1">
                Enter a valid non-negative original price.
              </div>
            }
          </div>

          <div class="col-12 col-md-6">
            <label class="field-label mt-0" for="finalPrice">
              FINAL CHECKOUT PRICE
            </label>
            <input
              id="finalPrice"
              type="number"
              min="0"
              step="0.01"
              class="form-control nazarix-control url-input"
              formControlName="finalPrice"
              placeholder="Example: 1200" />
            @if (form.controls.finalPrice.invalid && form.controls.finalPrice.touched) {
              <div class="text-danger small mt-1">
                Enter a valid non-negative final price.
              </div>
            }
          </div>
        </div>

        <div class="scanner-actions">
          <button
            type="submit"
            class="primary-btn scan-button"
            [disabled]="form.invalid || loading()">
            {{ loading() ? 'Analysing price...' : 'Analyse price →' }}
          </button>
          <button type="button" class="secondary-btn" (click)="reset()">
            Clear prices
          </button>
        </div>
      </form>

      @if (errorMessage()) {
        <div class="api-error-banner" role="alert">
          {{ errorMessage() }}
        </div>
      }

      @if (result(); as report) {
        <section class="results-section mt-4" aria-live="polite">
          <div class="results-heading">
            <div>
              <span class="panel-kicker">PRICE ANALYSIS REPORT</span>
              <h2>{{ report.priceIncreased ? 'Checkout Price Increase Detected' : 'Price Comparison Summary' }}</h2>
              <p>{{ report.message }}</p>
            </div>
            <span
              class="severity"
              [class.high]="report.priceIncreased"
              [class.low]="!report.priceIncreased">
              {{ report.priceIncreased ? 'Price Increased' : 'No Increase' }}
            </span>
          </div>

          <div class="row g-3 mt-2">
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Advertised</span>
                <strong>{{ report.originalPrice | number:'1.2-2' }}</strong>
                <small>Initial displayed price</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Final Price</span>
                <strong>{{ report.finalPrice | number:'1.2-2' }}</strong>
                <small>Checkout total</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Difference</span>
                <strong>{{ report.difference > 0 ? '+' : '' }}{{ report.difference | number:'1.2-2' }}</strong>
                <small>Net price change</small>
              </div>
            </div>
            <div class="col-12 col-md-3">
              <div class="metric-card h-100">
                <span>Percentage Change</span>
                <strong>{{ report.percentageChange | number:'1.2-2' }}%</strong>
                <small>Relative to advertised</small>
              </div>
            </div>
          </div>

          <div class="integrity-note">
            <span>✳</span>
            <p>
              <strong>Disclaimer:</strong>
              This comparison uses prices entered by the user. It does not independently verify a retailer's checkout charges.
            </p>
          </div>
        </section>
      }
    </div>

    <div class="scanner-panel mt-4">
      <div class="panel-heading mb-4">
        <div>
          <span class="panel-kicker">WHAT-IF & RECURRING COST SIMULATOR</span>
          <h2>{{ i18n.t('price.whatIfTitle') }}</h2>
          <p>{{ i18n.t('price.whatIfSubtitle') }}</p>
        </div>
        <span class="scanner-icon">◈</span>
      </div>

      <form [formGroup]="whatIfForm" (ngSubmit)="simulate()" novalidate>
        <div class="row g-3">
          <div class="col-12 col-md-4">
            <label class="field-label mt-0" for="wiAdvertised">ADVERTISED PRICE</label>
            <input id="wiAdvertised" type="number" min="0" step="0.01" class="form-control nazarix-control" formControlName="advertisedPrice" />
          </div>
          <div class="col-12 col-md-4">
            <label class="field-label mt-0" for="wiShipping">SHIPPING FEE</label>
            <input id="wiShipping" type="number" min="0" step="0.01" class="form-control nazarix-control" formControlName="shippingFee" />
          </div>
          <div class="col-12 col-md-4">
            <label class="field-label mt-0" for="wiConvenience">CONVENIENCE / HANDLING FEE</label>
            <input id="wiConvenience" type="number" min="0" step="0.01" class="form-control nazarix-control" formControlName="convenienceOrHandlingFee" />
          </div>
          <div class="col-12 col-md-4">
            <label class="field-label mt-0" for="wiTax">TAXES</label>
            <input id="wiTax" type="number" min="0" step="0.01" class="form-control nazarix-control" formControlName="taxAmount" />
          </div>
          <div class="col-12 col-md-4">
            <label class="field-label mt-0" for="wiAddons">OPTIONAL / PRESELECTED ADD-ONS</label>
            <input id="wiAddons" type="number" min="0" step="0.01" class="form-control nazarix-control" formControlName="optionalAddOnsTotal" />
          </div>
          <div class="col-12 col-md-2">
            <label class="field-label mt-0" for="wiMonthly">MONTHLY FEE</label>
            <input id="wiMonthly" type="number" min="0" step="0.01" class="form-control nazarix-control" formControlName="monthlySubscriptionFee" />
          </div>
          <div class="col-12 col-md-2">
            <label class="field-label mt-0" for="wiMonths">MONTHS</label>
            <input id="wiMonths" type="number" min="1" max="60" class="form-control nazarix-control" formControlName="subscriptionMonths" />
          </div>
        </div>

        <div class="d-flex flex-wrap gap-4 mt-3">
          <label class="d-flex align-items-center gap-2 small">
            <input type="checkbox" formControlName="removeOptionalAddOns" />
            Remove optional add-ons in What-If
          </label>
          <label class="d-flex align-items-center gap-2 small">
            <input type="checkbox" formControlName="avoidRecurringRenewal" />
            Cancel recurring auto-renewal in What-If
          </label>
        </div>

        <div class="scanner-actions">
          <button type="submit" class="primary-btn scan-button" [disabled]="whatIfForm.invalid || simLoading()">
            {{ simLoading() ? 'Simulating...' : 'Run What-If Simulation →' }}
          </button>
        </div>
      </form>

      @if (simError()) {
        <div class="api-error-banner" role="alert">{{ simError() }}</div>
      }

      @if (simResult(); as sim) {
        <section class="results-section mt-4" aria-live="polite">
          <div class="row g-3">
            <div class="col-6 col-md-3">
              <div class="metric-card h-100">
                <span>Checkout Total</span>
                <strong>{{ sim.immediateCheckoutTotal | number:'1.2-2' }}</strong>
                <small>{{ sim.hiddenFeePercentageOfAdvertised | number:'1.2-2' }}% fee markup</small>
              </div>
            </div>
            <div class="col-6 col-md-3">
              <div class="metric-card h-100">
                <span>Projected TCO</span>
                <strong>{{ sim.projectedTotalWithSubscription | number:'1.2-2' }}</strong>
                <small>With recurring charges</small>
              </div>
            </div>
            <div class="col-6 col-md-3">
              <div class="metric-card h-100">
                <span>What-If Total</span>
                <strong>{{ sim.whatIfAdjustedTotal | number:'1.2-2' }}</strong>
                <small>After opt-outs</small>
              </div>
            </div>
            <div class="col-6 col-md-3">
              <div class="metric-card h-100">
                <span>Potential Savings</span>
                <strong>{{ sim.potentialSavings | number:'1.2-2' }}</strong>
                <small>Avoidable cost</small>
              </div>
            </div>
          </div>

          <ul class="mt-3 mb-0 small text-secondary">
            @for (note of sim.breakdownNotes; track note) {
              <li>{{ note }}</li>
            }
          </ul>
        </section>
      }
    </div>
  `
})
export class TruePriceSimulatorComponent {
  private readonly fb = inject(FormBuilder);
  private readonly priceApi = inject(PriceApiService);
  readonly i18n = inject(I18nService);

  readonly form = this.fb.group({
    originalPrice: [null as number | null, [Validators.required, Validators.min(0)]],
    finalPrice: [null as number | null, [Validators.required, Validators.min(0)]]
  });

  readonly whatIfForm = this.fb.group({
    advertisedPrice: [1000, [Validators.required, Validators.min(0)]],
    shippingFee: [49, [Validators.min(0)]],
    convenienceOrHandlingFee: [99, [Validators.min(0)]],
    taxAmount: [180, [Validators.min(0)]],
    optionalAddOnsTotal: [149, [Validators.min(0)]],
    monthlySubscriptionFee: [199, [Validators.min(0)]],
    subscriptionMonths: [12, [Validators.min(1), Validators.max(60)]],
    removeOptionalAddOns: [true],
    avoidRecurringRenewal: [true]
  });

  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly result = signal<PriceAnalysisResult | null>(null);

  readonly simLoading = signal(false);
  readonly simError = signal<string | null>(null);
  readonly simResult = signal<WhatIfSimulationResult | null>(null);

  analyze(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.loading()) {
      return;
    }

    const originalPrice = Number(this.form.controls.originalPrice.value);
    const finalPrice = Number(this.form.controls.finalPrice.value);

    this.loading.set(true);
    this.errorMessage.set(null);
    this.result.set(null);

    this.priceApi.analyzePrice({ originalPrice, finalPrice }).subscribe({
      next: response => {
        this.result.set(response);
        this.loading.set(false);
      },
      error: err => {
        this.errorMessage.set(
          extractApiErrorMessage(err, 'Price analysis failed.')
        );
        this.loading.set(false);
      }
    });
  }

  simulate(): void {
    this.whatIfForm.markAllAsTouched();
    if (this.whatIfForm.invalid || this.simLoading()) {
      return;
    }

    const v = this.whatIfForm.getRawValue();
    this.simLoading.set(true);
    this.simError.set(null);

    this.priceApi.simulateWhatIf({
      advertisedPrice: Number(v.advertisedPrice ?? 0),
      shippingFee: Number(v.shippingFee ?? 0),
      convenienceOrHandlingFee: Number(v.convenienceOrHandlingFee ?? 0),
      taxAmount: Number(v.taxAmount ?? 0),
      optionalAddOnsTotal: Number(v.optionalAddOnsTotal ?? 0),
      monthlySubscriptionFee: Number(v.monthlySubscriptionFee ?? 0),
      subscriptionMonths: Number(v.subscriptionMonths ?? 12),
      removeOptionalAddOns: Boolean(v.removeOptionalAddOns),
      avoidRecurringRenewal: Boolean(v.avoidRecurringRenewal)
    }).subscribe({
      next: response => {
        this.simResult.set(response);
        this.simLoading.set(false);
      },
      error: err => {
        this.simError.set(extractApiErrorMessage(err, 'What-if simulation failed.'));
        this.simLoading.set(false);
      }
    });
  }

  reset(): void {
    this.form.reset();
    this.result.set(null);
    this.errorMessage.set(null);
  }
}
