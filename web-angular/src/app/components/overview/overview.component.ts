import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { I18nService } from '../../services/i18n.service';

@Component({
  selector: 'app-overview',
  standalone: true,
  template: `
    <div class="welcome-row">
      <div>
        <h1>{{ i18n.t('overview.title') }}</h1>
        <p class="subtitle">{{ i18n.t('overview.subtitle') }}</p>
      </div>
      <div class="date-chip">{{ i18n.t('overview.badge') }}</div>
    </div>

    <div class="hero-card">
      <div class="hero-copy">
        <div class="hero-label">
          <span class="pulse-dot"></span> {{ i18n.t('overview.heroEyebrow') }}
        </div>
        <h2>{{ i18n.t('overview.heroHeadline1') }}<br /><span>{{ i18n.t('overview.heroHeadline2') }}</span></h2>
        <p>{{ i18n.t('overview.heroBody') }}</p>
        <button type="button" class="primary-btn" (click)="goTo('/scanner')">
          {{ i18n.t('overview.heroCta') }} <span>→</span>
        </button>
      </div>
      <div class="hero-visual" aria-hidden="true">
        <div class="orbit orbit-one"></div>
        <div class="orbit orbit-two"></div>
        <div class="orbit-core"><span>N</span></div>
        <div class="orbit-caption">SEE BEYOND</div>
      </div>
    </div>

    <div class="section-heading">
      <div>
        <h3>{{ i18n.t('overview.sectionTitle') }}</h3>
        <p>{{ i18n.t('overview.sectionSubtitle') }}</p>
      </div>
      <span class="preview-label">{{ i18n.t('overview.modulePreview') }}</span>
    </div>

    <div class="row g-3">
      <div class="col-12 col-md-6">
        <button type="button" class="module-card w-100 h-100" (click)="goTo('/scanner')">
          <span class="module-icon cyan">⌕</span>
          <span class="module-title">{{ i18n.t('mod.scanner.title') }}</span>
          <span class="module-description">{{ i18n.t('mod.scanner.desc') }}</span>
          <span class="module-link">{{ i18n.t('overview.explore') }} <b>↗</b></span>
        </button>
      </div>

      <div class="col-12 col-md-6">
        <button type="button" class="module-card w-100 h-100" (click)="goTo('/visual-truth-lens')">
          <span class="module-icon violet">◎</span>
          <span class="module-title">{{ i18n.t('mod.visual.title') }}</span>
          <span class="module-description">{{ i18n.t('mod.visual.desc') }}</span>
          <span class="module-link">{{ i18n.t('overview.explore') }} <b>↗</b></span>
        </button>
      </div>

      <div class="col-12 col-md-6">
        <button type="button" class="module-card w-100 h-100" (click)="goTo('/price-simulator')">
          <span class="module-icon blue">◇</span>
          <span class="module-title">{{ i18n.t('mod.price.title') }}</span>
          <span class="module-description">{{ i18n.t('mod.price.desc') }}</span>
          <span class="module-link">{{ i18n.t('overview.explore') }} <b>↗</b></span>
        </button>
      </div>

      <div class="col-12 col-md-6">
        <button type="button" class="module-card w-100 h-100" (click)="goTo('/ethical-mirror')">
          <span class="module-icon violet">◉</span>
          <span class="module-title">{{ i18n.t('mod.mirror.title') }}</span>
          <span class="module-description">{{ i18n.t('mod.mirror.desc') }}</span>
          <span class="module-link">{{ i18n.t('overview.explore') }} <b>↗</b></span>
        </button>
      </div>

      <div class="col-12 col-md-6">
        <button type="button" class="module-card w-100 h-100" (click)="goTo('/consumer-guardian')">
          <span class="module-icon cyan">⬡</span>
          <span class="module-title">{{ i18n.t('mod.guardian.title') }}</span>
          <span class="module-description">{{ i18n.t('mod.guardian.desc') }}</span>
          <span class="module-link">{{ i18n.t('overview.explore') }} <b>↗</b></span>
        </button>
      </div>

      <div class="col-12 col-md-6">
        <button type="button" class="module-card w-100 h-100" (click)="goTo('/evidence')">
          <span class="module-icon amber">▤</span>
          <span class="module-title">{{ i18n.t('mod.evidence.title') }}</span>
          <span class="module-description">{{ i18n.t('mod.evidence.desc') }}</span>
          <span class="module-link">{{ i18n.t('overview.explore') }} <b>↗</b></span>
        </button>
      </div>
    </div>

    <div class="integrity-note">
      <span>✳</span>
      <p>
        <strong>{{ i18n.t('overview.integrityLead') }}</strong>
        {{ i18n.t('overview.integrityBody') }}
      </p>
    </div>
  `
})
export class OverviewComponent {
  private readonly router = inject(Router);
  readonly i18n = inject(I18nService);

  goTo(path: string): void {
    void this.router.navigate([path]);
  }
}
