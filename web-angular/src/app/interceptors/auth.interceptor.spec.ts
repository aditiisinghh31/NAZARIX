import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../config/api.config';
import { AuthResponse, AuthService } from '../services/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  const baseUrl = 'http://localhost:5239';
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let auth: AuthService;

  const initialSession: AuthResponse = {
    accessToken: 'expired-or-old-token',
    accessTokenExpiresAtUtc: '2026-12-17T01:00:00Z',
    refreshToken: 'valid-refresh-token',
    refreshTokenExpiresAtUtc: '2026-12-24T01:00:00Z',
    user: {
      id: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
      email: 'alice@example.com',
      displayName: 'Alice',
      roles: ['Consumer']
    }
  };

  beforeEach(() => {
    globalThis.localStorage?.setItem('nazarix.auth.session', JSON.stringify(initialSession));
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => {
    httpMock.verify();
    globalThis.localStorage?.clear();
  });

  it('should attach Bearer token to API calls and skip external URLs', () => {
    http.get(`${baseUrl}/api/evidence`).subscribe();
    const apiReq = httpMock.expectOne(`${baseUrl}/api/evidence`);
    expect(apiReq.request.headers.get('Authorization')).toBe('Bearer expired-or-old-token');
    apiReq.flush({ totalRecords: 0, records: [] });

    http.get('https://external.example/data').subscribe();
    const extReq = httpMock.expectOne('https://external.example/data');
    expect(extReq.request.headers.has('Authorization')).toBe(false);
    extReq.flush({});
  });

  it('should refresh token on 401 and retry once, or clear session on refresh failure', () => {
    let succeeded = false;
    http.get(`${baseUrl}/api/evidence`).subscribe(() => (succeeded = true));

    const firstReq = httpMock.expectOne(`${baseUrl}/api/evidence`);
    firstReq.flush({}, { status: 401, statusText: 'Unauthorized' });

    const refreshReq = httpMock.expectOne(`${baseUrl}/api/v1/auth/refresh`);
    refreshReq.flush({
      ...initialSession,
      accessToken: 'new-access-token',
      refreshToken: 'new-refresh-token'
    });

    const retriedReq = httpMock.expectOne(`${baseUrl}/api/evidence`);
    expect(retriedReq.request.headers.get('Authorization')).toBe('Bearer new-access-token');
    retriedReq.flush({ totalRecords: 0, records: [] });
    expect(succeeded).toBe(true);

    // Next 401 where refresh fails clears session
    let errored = false;
    http.get(`${baseUrl}/api/evidence`).subscribe({ error: () => (errored = true) });

    httpMock.expectOne(`${baseUrl}/api/evidence`).flush({}, { status: 401, statusText: 'Unauthorized' });
    httpMock.expectOne(`${baseUrl}/api/v1/auth/refresh`).flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(errored).toBe(true);
    expect(auth.isAuthenticated()).toBe(false);
  });
});
