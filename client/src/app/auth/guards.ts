import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Session } from './session';

export const signedInOnly: CanActivateFn = (_route, state) =>
  inject(Session).user()
    ? true
    : inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });

export const adminOnly: CanActivateFn = (route, state) => {
  const session = inject(Session);
  if (!session.user()) {
    return signedInOnly(route, state);
  }
  return session.isAdmin() ? true : inject(Router).createUrlTree(['/']);
};
