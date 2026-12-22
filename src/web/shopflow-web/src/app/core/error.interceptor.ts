import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ToastService } from '../shared/toast.service';

export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const toast = inject(ToastService);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const detail =
          typeof error.error?.detail === 'string'
            ? error.error.detail
            : error.status === 0
              ? 'The service could not be reached. Please try again.'
              : `The request failed (${error.status}).`;
        toast.show(detail);
      } else {
        toast.show('Something went wrong while processing the request.');
      }

      return throwError(() => error);
    }),
  );
};
