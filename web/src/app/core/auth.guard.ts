import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  return (
    auth.isLoggedIn() ||
    inject(Router).createUrlTree(['/login'], {
      queryParams: { returnUrl: state.url },
    })
  );
};

// Chỉ để ẩn UI: quyền thật do API kiểm (403 nếu không phải Admin).
export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isAdmin() || inject(Router).createUrlTree(['/']);
};
