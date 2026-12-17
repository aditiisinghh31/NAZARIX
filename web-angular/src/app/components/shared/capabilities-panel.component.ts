import { Component, Input } from '@angular/core';
import { AnalysisCapability } from '../../services/visual-truth-api.service';

@Component({
  selector: 'app-capabilities-panel',
  standalone: true,
  template: `
    <div class="scanner-info mt-3" aria-label="Analysis capabilities and limitations">
      <span class="panel-kicker">SYSTEM TRANSPARENCY</span>
      <h3>{{ title }}</h3>
      <p>
        NAZARIX reports exact inspection checks run on your input and explicitly identifies unavailable analysis engines.
      </p>

      @for (cap of capabilities; track cap.capability) {
        <div class="check-item">
          <span>{{ cap.available ? '✓' : '!' }}</span>
          <div class="w-100">
            <div class="d-flex justify-content-between align-items-center gap-2 flex-wrap">
              <strong>{{ cap.capability }}</strong>
              <span
                class="severity"
                [class.low]="cap.available"
                [class.medium]="!cap.available">
                {{ cap.available ? 'Active' : 'Unavailable' }}
              </span>
            </div>
            <small>{{ cap.detail }}</small>
          </div>
        </div>
      }
    </div>
  `
})
export class CapabilitiesPanelComponent {
  @Input({ required: true }) capabilities: readonly AnalysisCapability[] = [];
  @Input() title = 'Active capabilities & limits';
}
