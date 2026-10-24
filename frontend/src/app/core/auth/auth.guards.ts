import { CanActivateFn, Router } from "@angular/router";
import { AuthService } from "./services/auth.service";
import { inject } from "@angular/core";

export const authGuard: CanActivateFn = () =>
  inject(AuthService).isAuthenticated() ? true : inject(Router).createUrlTree(['/login']);

export const guestGuard: CanActivateFn = () =>
    inject(AuthService).isAuthenticated() ? inject(Router).createUrlTree(['/home']) : true