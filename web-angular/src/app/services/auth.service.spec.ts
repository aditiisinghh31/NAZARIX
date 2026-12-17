import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../config/api.config';
import { AuthResponse, AuthService } from './auth.service';

describe('AuthService', () => {
  const baseUrl = 'http://localhost:5239';
  let service: AuthService;
  let httpMock: HttpTestingController;

  const sampleAuth: AuthResponse = {
    accessToken: 'access-token-1',
    accessTokenExpiresAtUtc: '2026-12-17T01:00:00Z',
    refreshToken: 'refresh-token-1',
    refreshTokenExpiresAtUtc: '2026-12-24T01:00:00Z',
    user: {
      id: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
      email: 'alice@example.com',
      displayName: 'Alice',
      roles: ['Consumer']
    }
  };

  beforeEach(() => {
    globalThis.localStorage?.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    globalThis.localStorage?.clear();
  });

  it('should register, store session, and expose roles', () => {
    service
      .register({
        email: 'alice@example.com',
        password: 'Strong!Password1',
        displayName: 'Alice'
      })
      .subscribe();

    const req = httpMock.expectOne(`${baseUrl}/api/v1/auth/register`);
    expect(req.request.method).toBe('POST');
    req.flush(sampleAuth);

    expect(service.isAuthenticated()).toBe(true);
    expect(service.getAccessToken()).toBe('access-token-1');
    expect(service.hasRole('Consumer')).toBe(true);
    expect(service.hasRole('Admin')).toBe(false);
  });

  it('should login, refresh tokens, and logout clearing session', () => {
    service.login({ email: 'alice@example.com', password: 'Strong!Password1' }).subscribe();
    httpMock.expectOne(`${baseUrl}/api/v1/auth/login`).flush(sampleAuth);

    service.refresh().subscribe();
    const refreshReq = httpMock.expectOne(`${baseUrl}/api/v1/auth/refresh`);
    expect(refreshReq.request.body).toEqual({ refreshToken: 'refresh-token-1' });
    refreshReq.flush({
      ...sampleAuth,
      accessToken: 'access-token-2',
      refreshToken: 'refresh-token-2'
    });

    expect(service.getAccessToken()).toBe('access-token-2');

    service.logout().subscribe();
    const logoutReq = httpMock.expectOne(`${baseUrl}/api/v1/auth/logout`);
    expect(logoutReq.request.body).toEqual({ refreshToken: 'refresh-token-2' });
    logoutReq.flush(null);

    expect(service.isAuthenticated()).toBe(false);
    expect(service.getAccessToken()).toBeNull();
  });
});
