import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { extractApiErrorMessage } from '../../interceptors/error.interceptor';
import {
  AdminApiService,
  AdminOverview,
  AdminUserSummary,
  AuditLogEntry,
  LegacyEvidenceOverview
} from '../../services/admin-api.service';
import { AuthService } from '../../services/auth.service';
import { ReviewStatus, SavedEvidenceItem } from '../../services/evidence-api.service';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [DatePipe],
  template: `
    <div class="welcome-row">
      <div>
        <h1>Admin & Moderation Console<span class="heading-period">.</span></h1>
        <p class="subtitle">
          Manage roles, moderate cross-owner evidence, inspect legacy SQLite imports, and review immutable audit logs.
        </p>
      </div>
      <div class="date-chip">
        GOVERNANCE <span>·</span> {{ isAdmin() ? 'ADMIN' : 'REVIEWER' }}
      </div>
    </div>

    @if (errorMessage()) {
      <div class="api-error-banner mb-3" role="alert">{{ errorMessage() }}</div>
    }
    @if (statusMessage()) {
      <div class="example-hint mb-3" role="status">
        <span>✓</span>
        <p>{{ statusMessage() }}</p>
      </div>
    }

    @if (overview(); as stats) {
      <div class="row g-3 mb-4">
        <div class="col-6 col-md-3">
          <div class="finding-card h-100">
            <span class="panel-kicker">USERS</span>
            <h2 class="mt-2 mb-0">{{ stats.totalUsers }}</h2>
            <small class="text-secondary">{{ stats.lockedUsers }} locked</small>
          </div>
        </div>
        <div class="col-6 col-md-3">
          <div class="finding-card h-100">
            <span class="panel-kicker">SAVED EVIDENCE</span>
            <h2 class="mt-2 mb-0">{{ stats.totalSavedEvidence }}</h2>
            <small class="text-secondary">{{ stats.needsReviewCount }} needs review · {{ stats.highSeverityCount }} high</small>
          </div>
        </div>
        <div class="col-6 col-md-3">
          <div class="finding-card h-100">
            <span class="panel-kicker">LEGACY ARCHIVE</span>
            <h2 class="mt-2 mb-0">{{ stats.legacyEvidenceRecordsCount }}</h2>
            <small class="text-secondary">{{ stats.legacyImportBatchesCount }} import batch(es)</small>
          </div>
        </div>
        <div class="col-6 col-md-3">
          <div class="finding-card h-100">
            <span class="panel-kicker">AUDIT TRAIL</span>
            <h2 class="mt-2 mb-0">{{ stats.auditLogsCount }}</h2>
            <small class="text-secondary">Immutable admin events</small>
          </div>
        </div>
      </div>
    }

    <div class="d-flex flex-wrap gap-2 mb-4" role="tablist">
      <button
        type="button"
        class="secondary-btn"
        [class.primary-btn]="activeTab() === 'moderation'"
        (click)="activeTab.set('moderation')">
        Evidence Moderation ({{ moderationRecords().length }})
      </button>
      @if (isAdmin()) {
        <button
          type="button"
          class="secondary-btn"
          [class.primary-btn]="activeTab() === 'users'"
          (click)="activeTab.set('users')">
          Users & Roles ({{ users().length }})
        </button>
      }
      <button
        type="button"
        class="secondary-btn"
        [class.primary-btn]="activeTab() === 'legacy'"
        (click)="activeTab.set('legacy')">
        Legacy SQLite Records ({{ legacyOverview()?.totalRecords ?? 0 }})
      </button>
      @if (isAdmin()) {
        <button
          type="button"
          class="secondary-btn"
          [class.primary-btn]="activeTab() === 'audit'"
          (click)="activeTab.set('audit')">
          Audit Logs ({{ auditLogs().length }})
        </button>
      }
      <button type="button" class="secondary-btn ms-auto" (click)="loadAll()">
        {{ loading() ? 'Refreshing...' : 'Refresh All' }}
      </button>
    </div>

    @if (activeTab() === 'moderation') {
      <section class="scanner-panel">
        <div class="panel-heading mb-3">
          <div>
            <span class="panel-kicker">CROSS-OWNER MODERATION QUEUE</span>
            <h2>Review persisted dark-pattern findings</h2>
          </div>
        </div>
        @if (moderationRecords().length === 0) {
          <p class="text-secondary mb-0">No saved evidence records found across accounts yet.</p>
        } @else {
          <div class="d-flex flex-column gap-3">
            @for (item of moderationRecords(); track item.id) {
              <div class="finding-card">
                <div class="d-flex justify-content-between align-items-start flex-wrap gap-2">
                  <div>
                    <span class="panel-kicker">{{ item.ruleId }} · {{ item.severity }}</span>
                    <h3 class="mt-1 mb-1">{{ item.category }}</h3>
                    <small class="text-secondary">
                      Owner: {{ item.ownerId }} · Status: <strong>{{ item.reviewStatus }}</strong>
                    </small>
                  </div>
                  <div class="d-flex gap-2 flex-wrap">
                    <button
                      type="button"
                      class="secondary-btn"
                      [disabled]="item.reviewStatus === 'Needs Review'"
                      (click)="moderate(item, 'Needs Review')">
                      Needs Review
                    </button>
                    <button
                      type="button"
                      class="secondary-btn"
                      [disabled]="item.reviewStatus === 'Reviewed'"
                      (click)="moderate(item, 'Reviewed')">
                      Mark Reviewed
                    </button>
                    <button
                      type="button"
                      class="secondary-btn"
                      [disabled]="item.reviewStatus === 'Dismissed'"
                      (click)="moderate(item, 'Dismissed')">
                      Dismiss
                    </button>
                  </div>
                </div>
                <p class="mt-2 mb-1"><strong>Phrase:</strong> "{{ item.evidence }}"</p>
                <p class="mb-0 text-secondary">{{ item.explanation }}</p>
              </div>
            }
          </div>
        }
      </section>
    }

    @if (activeTab() === 'users' && isAdmin()) {
      <section class="scanner-panel">
        <div class="panel-heading mb-3">
          <div>
            <span class="panel-kicker">ROLE-BASED ACCESS CONTROL</span>
            <h2>User accounts & permissions</h2>
          </div>
        </div>
        <div class="table-responsive">
          <table class="table table-dark table-hover align-middle mb-0">
            <thead>
              <tr>
                <th>User</th>
                <th>Roles</th>
                <th>Evidence</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (user of users(); track user.id) {
                <tr>
                  <td>
                    <div class="fw-semibold">{{ user.displayName }}</div>
                    <small class="text-secondary">{{ user.email }}</small>
                  </td>
                  <td>{{ user.roles.join(', ') }}</td>
                  <td>{{ user.savedEvidenceCount }}</td>
                  <td>{{ user.isLockedOut ? 'Locked' : 'Active' }}</td>
                  <td>
                    <div class="d-flex gap-2 flex-wrap">
                      <button
                        type="button"
                        class="secondary-btn"
                        (click)="toggleRole(user, 'Reviewer')">
                        {{ user.roles.includes('Reviewer') ? 'Remove Reviewer' : 'Grant Reviewer' }}
                      </button>
                      <button
                        type="button"
                        class="secondary-btn"
                        (click)="toggleRole(user, 'Admin')">
                        {{ user.roles.includes('Admin') ? 'Remove Admin' : 'Grant Admin' }}
                      </button>
                      <button
                        type="button"
                        class="secondary-btn"
                        (click)="toggleLock(user)">
                        {{ user.isLockedOut ? 'Unlock' : 'Lock' }}
                      </button>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    }

    @if (activeTab() === 'legacy') {
      <section class="scanner-panel">
        <div class="panel-heading mb-3">
          <div>
            <span class="panel-kicker">READ-ONLY LEGACY TRACEABILITY</span>
            <h2>Migrated SQLite prototype evidence</h2>
            <p>
              Preserves verbatim original GUIDs, timestamps, and duplicate flags without fabricating users or scans.
            </p>
          </div>
        </div>
        @if (legacyOverview(); as legacy) {
          @if (legacy.batches.length === 0) {
            <p class="text-secondary mb-0">
              No legacy batches imported yet. Run <code>Nazarix.DataMigrator</code> against SQL Server to import the 52 prototype records.
            </p>
          } @else {
            <div class="mb-3 d-flex flex-wrap gap-3">
              @for (batch of legacy.batches; track batch.id) {
                <div class="finding-card">
                  <strong>{{ batch.sourceDatabaseName }}</strong>
                  <div class="small text-secondary">
                    Schema: {{ batch.sourceSchemaVariant }} · Imported {{ batch.recordsImported }}/{{ batch.recordsRead }} · Flagged duplicates: {{ batch.duplicateFlaggedCount }}
                  </div>
                </div>
              }
            </div>
            <div class="d-flex flex-column gap-2">
              @for (rec of legacy.records; track rec.id) {
                <div class="finding-card">
                  <div class="d-flex justify-content-between flex-wrap gap-2">
                    <strong>{{ rec.category }} ({{ rec.sourceDatabase }})</strong>
                    <span class="small text-secondary">
                      {{ rec.reviewStatus }} · Dup: {{ rec.duplicateReviewStatus }} · {{ rec.originalCreatedAtUtc | date:'medium' }}
                    </span>
                  </div>
                  <div class="small text-secondary">ID: {{ rec.id }} · URL: {{ rec.rawPageUrl || 'N/A' }}</div>
                  <p class="mb-0 mt-1">{{ rec.explanation }}</p>
                </div>
              }
            </div>
          }
        }
      </section>
    }

    @if (activeTab() === 'audit' && isAdmin()) {
      <section class="scanner-panel">
        <div class="panel-heading mb-3">
          <div>
            <span class="panel-kicker">COMPLIANCE & GOVERNANCE</span>
            <h2>Administrative audit logs</h2>
          </div>
        </div>
        @if (auditLogs().length === 0) {
          <p class="text-secondary mb-0">No administrative actions recorded yet.</p>
        } @else {
          <div class="d-flex flex-column gap-2">
            @for (log of auditLogs(); track log.id) {
              <div class="finding-card">
                <div class="d-flex justify-content-between flex-wrap gap-2">
                  <strong>{{ log.action }} · {{ log.entityType }}</strong>
                  <span class="small text-secondary">{{ log.createdAtUtc | date:'medium' }}</span>
                </div>
                <p class="mb-1">{{ log.summary }}</p>
                <small class="text-secondary">
                  Actor: {{ log.actorEmail || log.actorUserId || 'System' }} · Entity ID: {{ log.entityId }}
                </small>
              </div>
            }
          </div>
        }
      </section>
    }
  `
})
export class AdminComponent implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly auth = inject(AuthService);

  readonly isAdmin = computed(() => this.auth.hasRole('Admin'));
  readonly activeTab = signal<'moderation' | 'users' | 'legacy' | 'audit'>('moderation');
  readonly loading = signal(false);
  readonly errorMessage = signal('');
  readonly statusMessage = signal('');

  readonly overview = signal<AdminOverview | null>(null);
  readonly users = signal<AdminUserSummary[]>([]);
  readonly moderationRecords = signal<SavedEvidenceItem[]>([]);
  readonly auditLogs = signal<AuditLogEntry[]>([]);
  readonly legacyOverview = signal<LegacyEvidenceOverview | null>(null);

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.adminApi.getOverview().subscribe({
      next: data => this.overview.set(data),
      error: err => this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load admin overview.'))
    });

    this.adminApi.getAuditEvidence(100).subscribe({
      next: data => {
        this.moderationRecords.set(data.records);
        this.loading.set(false);
      },
      error: err => {
        this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load moderation queue.'));
        this.loading.set(false);
      }
    });

    this.adminApi.getLegacyEvidence(100).subscribe({
      next: data => this.legacyOverview.set(data),
      error: () => {
        // Non-blocking if legacy overview isn't populated.
      }
    });

    if (this.isAdmin()) {
      this.adminApi.getUsers().subscribe({
        next: data => this.users.set(data),
        error: err => this.errorMessage.set(extractApiErrorMessage(err, 'Failed to load users.'))
      });
      this.adminApi.getAuditLogs(100).subscribe({
        next: data => this.auditLogs.set(data),
        error: () => {
          // Non-blocking.
        }
      });
    }
  }

  moderate(item: SavedEvidenceItem, status: ReviewStatus): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
    this.adminApi.moderateEvidence(item.id, status, 'Admin/Reviewer triage').subscribe({
      next: updated => {
        this.moderationRecords.update(list => list.map(x => (x.id === updated.id ? updated : x)));
        this.statusMessage.set(`Updated ${updated.evidenceId} to ${updated.reviewStatus}.`);
        this.loadAll();
      },
      error: err => this.errorMessage.set(extractApiErrorMessage(err, 'Moderation update failed.'))
    });
  }

  toggleRole(user: AdminUserSummary, role: string): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
    const nextRoles = user.roles.includes(role)
      ? user.roles.filter(r => r !== role)
      : [...user.roles, role];
    if (nextRoles.length === 0) {
      nextRoles.push('Consumer');
    }

    this.adminApi.updateUserRoles(user.id, nextRoles).subscribe({
      next: updated => {
        this.users.update(list => list.map(u => (u.id === updated.id ? updated : u)));
        this.statusMessage.set(`Updated roles for ${updated.email}.`);
        this.loadAll();
      },
      error: err => this.errorMessage.set(extractApiErrorMessage(err, 'Role update failed.'))
    });
  }

  toggleLock(user: AdminUserSummary): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
    this.adminApi.setUserLockout(user.id, !user.isLockedOut, 'Admin action').subscribe({
      next: updated => {
        this.users.update(list => list.map(u => (u.id === updated.id ? updated : u)));
        this.statusMessage.set(`${updated.isLockedOut ? 'Locked' : 'Unlocked'} ${updated.email}.`);
        this.loadAll();
      },
      error: err => this.errorMessage.set(extractApiErrorMessage(err, 'Lockout update failed.'))
    });
  }
}
