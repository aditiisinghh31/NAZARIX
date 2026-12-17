import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, finalize, shareReplay, tap, throwError } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';

export interface UserProfile {
  id: string;
  email: string;
  displayName: string;
  roles: string[];
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  user: UserProfile;
}

export interface LoginPayload {
  email: string;
  password: string;
}

export interface RegisterPayload {
  email: string;
  password: string;
  displayName: string;
}

const STORAGE_KEY = 'nazarix.auth.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  private readonly sessionSignal = signal<AuthResponse | null>(this.readStoredSession());
  private refreshInFlight$: Observable<AuthResponse> | null = null;

  readonly session = this.sessionSignal.asReadonly();
  readonly currentUser = computed(() => this.sessionSignal()?.user ?? null);
  readonly isAuthenticated = computed(() => Boolean(this.sessionSignal()?.accessToken));

  getAccessToken(): string | null {
    return this.sessionSignal()?.accessToken ?? null;
  }

  getRefreshToken(): string | null {
    return this.sessionSignal()?.refreshToken ?? null;
  }

  hasRole(role: string): boolean {
    return this.currentUser()?.roles.includes(role) ?? false;
  }

  register(payload: RegisterPayload): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${this.baseUrl}/api/v1/auth/register`, payload)
      .pipe(tap(response => this.setSession(response)));
  }

  login(payload: LoginPayload): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${this.baseUrl}/api/v1/auth/login`, payload)
      .pipe(tap(response => this.setSession(response)));
  }

  refresh(): Observable<AuthResponse> {
    const refreshToken = this.getRefreshToken();
    if (!refreshToken) {
      return throwError(() => new Error('No refresh token available.'));
    }

    if (!this.refreshInFlight$) {
      this.refreshInFlight$ = this.http
        .post<AuthResponse>(`${this.baseUrl}/api/v1/auth/refresh`, { refreshToken })
        .pipe(
          tap(response => this.setSession(response)),
          finalize(() => {
            this.refreshInFlight$ = null;
          }),
          shareReplay(1)
        );
    }

    return this.refreshInFlight$;
  }

  logout(): Observable<void> {
    const refreshToken = this.getRefreshToken();
    if (!refreshToken) {
      this.clearSession();
      return new Observable<void>(observer => {
        observer.next();
        observer.complete();
      });
    }

    return this.http
      .post<void>(`${this.baseUrl}/api/v1/auth/logout`, { refreshToken })
      .pipe(finalize(() => this.clearSession()));
  }

  clearSession(): void {
    this.sessionSignal.set(null);
    try {
      globalThis.localStorage?.removeItem(STORAGE_KEY);
    } catch {
      // Ignore storage access errors in restricted environments.
    }
  }

  private setSession(response: AuthResponse): void {
    this.sessionSignal.set(response);
    try {
      globalThis.localStorage?.setItem(STORAGE_KEY, JSON.stringify(response));
    } catch {
      // Ignore storage access errors in restricted environments.
    }
  }

  private readStoredSession(): AuthResponse | null {
    try {
      const raw = globalThis.localStorage?.getItem(STORAGE_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw) as AuthResponse;
      return parsed?.accessToken ? parsed : null;
    } catch {
      return null;
    }
  }
}
