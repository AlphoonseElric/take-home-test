import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { ApiErrorResponse } from '../models/api-error-response.model';
import { AppHttpError } from './app-http-error.model';

/** Turns every failed HttpResponse into an AppHttpError, and force-logs-out on a 401. */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401 && !req.url.includes('/auth/login')) {
        authService.logout();
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      }

      return throwError(() => toAppHttpError(error));
    }),
  );
};

function toAppHttpError(error: HttpErrorResponse): AppHttpError {
  if (error.status === 0) {
    return { message: 'Cannot reach the server. Check your connection and try again.' };
  }

  const body = error.error as ApiErrorResponse | null;
  return {
    status: error.status,
    message: body?.message ?? 'Something went wrong. Please try again.',
    fieldErrors: body?.errors,
    correlationId: body?.correlationId,
  };
}
