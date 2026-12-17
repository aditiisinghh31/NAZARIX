import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="auth-shell">
      <section class="auth-card">
        <span class="panel-kicker">NAZARIX IDENTITY</span>
        <h1>Create your NAZARIX account</h1>
        <p class="auth-subtitle">
          Save and review shopping evidence privately. Passwords require 8+ characters with upper, lower, number, and symbol.
        </p>

        @if (errorMessage()) {
          <div class="api-error-banner" role="alert">{{ errorMessage() }}</div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          <label class="field-label" for="registerName">DISPLAY NAME</label>
          <input
            id="registerName"
            type="text"
            autocomplete="name"
            class="form-control nazarix-control url-input"
            formControlName="displayName"
            placeholder="Your name" />
          @if (form.controls.displayName.invalid && form.controls.displayName.touched) {
            <div class="text-danger small mt-1">Enter at least 2 characters.</div>
          }

          <label class="field-label" for="registerEmail">EMAIL ADDRESS</label>
          <input
            id="registerEmail"
            type="email"
            autocomplete="email"
            class="form-control nazarix-control url-input"
            formControlName="email"
            placeholder="you@example.com" />
          @if (form.controls.email.invalid && form.controls.email.touched) {
            <div class="text-danger small mt-1">Enter a valid email address.</div>
          }

          <label class="field-label" for="registerPassword">PASSWORD</label>
          <input
            id="registerPassword"
            type="password"
            autocomplete="new-password"
            class="form-control nazarix-control url-input"
            formControlName="password"
            placeholder="At least 8 characters" />
          @if (form.controls.password.invalid && form.controls.password.touched) {
            <div class="text-danger small mt-1">
              Password must be at least 8 characters with uppercase, lowercase, number, and symbol.
            </div>
          }

          <div class="auth-actions">
            <button
              type="submit"
              class="primary-btn"
              [disabled]="form.invalid || submitting()">
              {{ submitting() ? 'Creating account...' : 'Register →' }}
            </button>

            <a routerLink="/login" class="secondary-btn auth-link">
              Already have an account?
            </a>
          </div>
        </form>
      </section>
    </div>
  `
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    displayName: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]]
  });

  submit(): void {
    if (this.form.invalid || this.submitting()) return;

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.auth.register(this.form.getRawValue()).subscribe({
      next: () => {
        this.submitting.set(false);
        void this.router.navigate(['/evidence']);
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.errorMessage.set(
          err.error?.detail || 'Registration failed. Check password complexity and email.'
        );
      }
    });
  }
}
