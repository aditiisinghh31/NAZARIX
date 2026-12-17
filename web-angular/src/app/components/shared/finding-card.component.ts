import { Component, EventEmitter, Input, Output } from '@angular/core';
import { Finding } from '../../services/scanner.service';

@Component({
  selector: 'app-finding-card',
  standalone: true,
  template: `
    <article class="finding-card">
      <div class="finding-top">
        <div>
          <span class="finding-label">POTENTIAL SIGNAL</span>
          <h3>{{ finding.category }}</h3>
        </div>

        <span
          class="severity"
          [class.high]="finding.severity === 'High'"
          [class.medium]="finding.severity === 'Medium'"
          [class.low]="finding.severity === 'Low'">
          {{ finding.severity }} attention
        </span>
      </div>

      <div class="finding-metadata">
        <div>
          <span>EVIDENCE ID</span>
          <strong>{{ finding.evidenceId }}</strong>
        </div>
        <div>
          <span>DETECTION RULE</span>
          <strong>{{ finding.ruleId }}</strong>
        </div>
        <div>
          <span>SOURCE CHARACTERS</span>
          <strong>{{ finding.sourceStart }}–{{ finding.sourceEnd }}</strong>
        </div>
      </div>

      <div class="evidence-box">
        <span>DETECTED PHRASE</span>
        <strong>“{{ finding.evidence }}”</strong>
      </div>

      @if (finding.context) {
        <div class="evidence-context">
          <span>SOURCE CONTEXT</span>
          <p>{{ finding.context }}</p>
        </div>
      }

      <p>{{ finding.explanation }}</p>

      <div class="recommendation">
        <strong>What you can do:</strong>
        {{ finding.recommendation }}
      </div>

      <div class="evidence-actions">
        @if (saved) {
          <button type="button" class="secondary-btn" disabled>
            ✓ Added to Evidence
          </button>
        } @else if (saving) {
          <button type="button" class="primary-btn" disabled>
            Saving...
          </button>
        } @else {
          <button
            type="button"
            class="primary-btn"
            (click)="saveRequested.emit(finding)">
            {{ authenticated ? '+ Add to Evidence' : 'Sign in to save evidence →' }}
          </button>
        }
      </div>
    </article>
  `
})
export class FindingCardComponent {
  @Input({ required: true }) finding!: Finding;
  @Input() saved = false;
  @Input() saving = false;
  @Input() authenticated = false;

  @Output() saveRequested = new EventEmitter<Finding>();
}
