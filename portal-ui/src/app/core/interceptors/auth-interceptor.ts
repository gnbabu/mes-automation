import { inject } from '@angular/core';

import {
  HttpErrorResponse,
  HttpInterceptorFn
} from '@angular/common/http';

import { AuthService } from '@services';

import {
  catchError,
  throwError
} from 'rxjs';

export const authInterceptor:
  HttpInterceptorFn =
    (req, next) => {

      const authService =
        inject(AuthService);

      const token =
        authService.getToken();

      // ------------------------------------------------
      // IMPORTANT:
      // If the request already has Authorization,
      // preserve it.
      //
      // The SSO endpoint explicitly supplies the
      // Microsoft Entra access token.
      // ------------------------------------------------
      const hasAuthorizationHeader =
        req.headers.has('Authorization');

      const authReq =
        !hasAuthorizationHeader && token
          ? req.clone({
              setHeaders: {
                Authorization:
                  `Bearer ${token}`
              }
            })
          : req;

      return next(authReq).pipe(
        catchError(
          (error: HttpErrorResponse) => {

            const isSsoLogin =
              req.url.includes(
                '/Authentication/sso-login'
              );

            // A 401 during SSO is handled by the
            // SSO callback component.
            //
            // Do NOT call logout() because the
            // Automation Portal session has not
            // been established yet.
            if (
              error.status === 401 &&
              !isSsoLogin
            ) {
              authService.logout();
            }

            return throwError(
              () => error
            );
          }
        )
      );
    };