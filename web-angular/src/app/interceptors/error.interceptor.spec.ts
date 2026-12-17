import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiErrorService, errorInterceptor } from './error.interceptor';

describe('errorInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let apiError: ApiErrorService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting()
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    apiError = TestBed.inject(ApiErrorService);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should record ProblemDetails error message on non-401 failures', () => {
    http.patch('/api/evidence/1/review', {}).subscribe({ error: () => undefined });
    httpMock.expectOne('/api/evidence/1/review').flush(
      { detail: 'Concurrency conflict occurred.' },
      { status: 409, statusText: 'Conflict' }
    );

    expect(apiError.lastError()).toBe('Concurrency conflict occurred.');
  });

  it('should not record 401 errors handled by authInterceptor', () => {
    apiError.clear();
    http.get('/api/evidence').subscribe({ error: () => undefined });
    httpMock.expectOne('/api/evidence').flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(apiError.lastError()).toBeNull();
  });
});
