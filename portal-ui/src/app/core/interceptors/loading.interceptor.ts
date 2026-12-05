import { inject } from '@angular/core';

import {
  HttpContextToken,
  HttpInterceptorFn
} from '@angular/common/http';

import {
  LoadingService
} from '@services';

import {
  finalize
} from 'rxjs';


/*
 * Requests can set this context value to true
 * when they should NOT activate the global loader.
 *
 * Examples:
 * - Notification polling
 * - Notification popup refresh
 * - Background auto-refresh
 */
export const SKIP_GLOBAL_LOADING =
  new HttpContextToken<boolean>(
    () => false
  );


export const loadingInterceptor:
  HttpInterceptorFn =
  (req, next) => {

    const loadingService =
      inject(LoadingService);

    /*
     * Background/silent request.
     *
     * Do not show or hide the global loader.
     */
    if (
      req.context.get(
        SKIP_GLOBAL_LOADING
      )
    ) {
      return next(req);
    }

    console.log(
      '[LOADING] Request started:',
      req.url
    );

    loadingService.show();

    return next(req).pipe(
      finalize(() => {

        console.log(
          '[LOADING] Request finished:',
          req.url
        );

        loadingService.hide();
      })
    );
  };