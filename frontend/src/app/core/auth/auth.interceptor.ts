import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from "@angular/common/http";
import { inject } from "@angular/core";
import { AuthService } from "./services/auth.service";
import { Router } from "@angular/router";
import { catchError, switchMap, throwError } from "rxjs";


export const authInterceptor: HttpInterceptorFn = (req, next) => {
    const auth = inject(AuthService)
    const router = inject(Router)

    if (!req.url.startsWith('/api/') || req.url.startsWith('/api/auth/')) {
        return next(req)
    }

    return next(withToken(req, auth.accessToken())).pipe(
        catchError((error: unknown) => {
            if (!(error instanceof HttpErrorResponse) || error.status !== 401) {
                return throwError(() => error);
            }

            return auth.refresh().pipe(
                switchMap((newToken) => next(withToken(req, newToken))),
                catchError((refreshError: unknown) => {
                    void router.navigateByUrl('/login');
                    return throwError(() => refreshError);
                }),
            );
        }),
    );
}

function withToken(req: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  return token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;
}