import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthSession } from './auth-session.service';

export const requireAuthentication: CanActivateFn = (_route, state) => {
  const session = inject(AuthSession);
  const router = inject(Router);

  return session.isAuthenticated()
    ? true
    : router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: state.url } });
};
