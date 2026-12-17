import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="auth-shell">
      <section class="auth-card">
        <span class="panel-kicker">NAZARIX IDENTITY</span>
        <h1>Sign in to Evidence Studio</h1>
        <p class="auth-subtitle">
          Access your private saved evidence collection across sessions.
        </p>

        @if (errorMessage()) {
          <div class="api-error-banner" role="alert">{{ errorMessage() }}</div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          <label class="field-label" for="loginEmail">EMAIL ADDRESS</label>
          <input
            id="loginEmail"
            type="email"
            autocomplete="email"
            class="form-control nazarix-control url-input"
            formControlName="email"
            placeholder="you@example.com" />
          @if (form.controls.email.invalid && form.controls.email.touched) {
            <div class="text-danger small mt-1">Enter a valid email address.</div>
          }

          <label class="field-label" for="loginPassword">PASSWORD</label>
          <input
            id="loginPassword"
            type="password"
            autocomplete="current-password"
            class="form-control nazarix-control url-input"
            formControlName="password"
            placeholder="Enter your password" />
          @if (form.controls.password.invalid && form.controls.password.touched) {
            <div class="text-danger small mt-1">Password is required.</div>
          }

          <div class="auth-actions">
            <button
              type="submit"
              class="primary-btn"
              [disabled]="form.invalid || submitting()">
              {{ submitting() ? 'Signing in...' : 'Sign in →' }}
            </button>

            <a routerLink="/register" class="secondary-btn auth-link">
              Create account
            </a>
          </div>
        </form>
      </section>
    </div>
  `
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid || this.submitting()) return;

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        this.submitting.set(false);
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') || '/evidence';
        void this.router.navigateByUrl(returnUrl);
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.errorMessage.set(
          err.error?.detail || 'Invalid email or password.'
        );
      }
    });
  }
}
