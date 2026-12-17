import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, UrlTree } from '@angular/router';
import { API_BASE_URL } from '../config/api.config';
import { adminGuard } from './admin.guard';

describe('adminGuard', () => {
  beforeEach(() => {
    globalThis.localStorage?.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: 'http://localhost:5239' }
      ]
    });
  });

  afterEach(() => {
    globalThis.localStorage?.clear();
  });

  it('should redirect unauthenticated users to /login', () => {
    const result = TestBed.runInInjectionContext(() =>
      adminGuard({} as never, { url: '/admin' } as never)
    );
    expect(result instanceof UrlTree).toBe(true);
    const router = TestBed.inject(Router);
    expect(router.serializeUrl(result as UrlTree)).toContain('/login');
  });

  it('should allow Admin users and block plain Consumer users', () => {
    globalThis.localStorage?.setItem(
      'nazarix.auth.session',
      JSON.stringify({
        accessToken: 'jwt',
        accessTokenExpiresAtUtc: '2026-12-17T01:00:00Z',
        refreshToken: 'ref',
        refreshTokenExpiresAtUtc: '2026-12-24T01:00:00Z',
        user: { id: '1', email: 'a@b.com', displayName: 'A', roles: ['Consumer'] }
      })
    );

    const consumerResult = TestBed.runInInjectionContext(() =>
      adminGuard({} as never, { url: '/admin' } as never)
    );
    expect(consumerResult instanceof UrlTree).toBe(true);

    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: 'http://localhost:5239' }
      ]
    });
    globalThis.localStorage?.setItem(
      'nazarix.auth.session',
      JSON.stringify({
        accessToken: 'jwt',
        accessTokenExpiresAtUtc: '2026-12-17T01:00:00Z',
        refreshToken: 'ref',
        refreshTokenExpiresAtUtc: '2026-12-24T01:00:00Z',
        user: { id: '1', email: 'admin@b.com', displayName: 'Admin', roles: ['Admin'] }
      })
    );

    const adminResult = TestBed.runInInjectionContext(() =>
      adminGuard({} as never, { url: '/admin' } as never)
    );
    expect(adminResult).toBe(true);
  });
});
