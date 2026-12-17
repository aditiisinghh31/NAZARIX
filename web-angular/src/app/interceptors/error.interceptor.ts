import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class ApiErrorService {
  readonly lastError = signal<string | null>(null);

  clear(): void {
    this.lastError.set(null);
  }

  record(message: string): void {
    this.lastError.set(message);
  }
}

export function extractApiErrorMessage(err: unknown, fallback: string): string {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0) {
      return 'Unable to reach NAZARIX API server.';
    }

    const errors = err.error?.errors as Record<string, string[]> | undefined;
    if (errors) {
      const firstMessage = Object.values(errors).flat()[0];
      if (firstMessage) {
        return firstMessage;
      }
    }

    if (typeof err.error?.detail === 'string' && err.error.detail.trim()) {
      return err.error.detail;
    }

    if (typeof err.error?.title === 'string' && err.error.title.trim()) {
      return err.error.title;
    }
  }

  return fallback;
}

export async function extractBlobErrorMessage(
  err: unknown,
  fallback: string
): Promise<string> {
  if (err instanceof HttpErrorResponse && err.error instanceof Blob) {
    try {
      const raw = await err.error.text();
      if (raw.trim()) {
        const parsed = JSON.parse(raw) as {
          detail?: string;
          title?: string;
          errors?: Record<string, string[]>;
        };
        const firstValidation = parsed.errors
          ? Object.values(parsed.errors).flat()[0]
          : undefined;
        if (firstValidation) {
          return firstValidation;
        }
        if (typeof parsed.detail === 'string' && parsed.detail.trim()) {
          return parsed.detail;
        }
        if (typeof parsed.title === 'string' && parsed.title.trim()) {
          return parsed.title;
        }
      }
    } catch {
      // Fall back cleanly if non-JSON blob error.
    }
  }

  return extractApiErrorMessage(err, fallback);
}

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const errorService = inject(ApiErrorService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status !== 401) {
        const message = extractApiErrorMessage(
          error,
          `Request failed with status ${error.status || 'unknown'}.`
        );
        errorService.record(message);
      }

      return throwError(() => error);
    })
  );
};
