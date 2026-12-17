import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { authGuard } from './auth.guard';

describe('authGuard', () => {
  afterEach(() => {
    globalThis.localStorage?.clear();
  });

  it('should redirect unauthenticated users to /login with returnUrl', () => {
    globalThis.localStorage?.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    });

    const result = TestBed.runInInjectionContext(() =>
      authGuard(
        {} as ActivatedRouteSnapshot,
        { url: '/evidence' } as RouterStateSnapshot
      )
    );

    expect(result instanceof UrlTree).toBe(true);
    expect((result as UrlTree).toString()).toContain('/login?returnUrl=%2Fevidence');
  });

  it('should allow authenticated users', () => {
    globalThis.localStorage?.setItem(
      'nazarix.auth.session',
      JSON.stringify({
        accessToken: 'valid-token',
        accessTokenExpiresAtUtc: '2026-12-17T01:00:00Z',
        refreshToken: 'valid-refresh',
        refreshTokenExpiresAtUtc: '2026-12-24T01:00:00Z',
        user: { id: '1', email: 'a@b.com', displayName: 'A', roles: ['Consumer'] }
      })
    );

    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    });

    const result = TestBed.runInInjectionContext(() =>
      authGuard(
        {} as ActivatedRouteSnapshot,
        { url: '/evidence' } as RouterStateSnapshot
      )
    );

    expect(result).toBe(true);
  });
});
