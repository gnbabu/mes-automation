import { inject } from '@angular/core';

import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  Router
} from '@angular/router';

import {
  catchError,
  map,
  of
} from 'rxjs';

import {
  NavigationService
} from '@services';

export const navigationGuard: CanActivateFn = (
  route: ActivatedRouteSnapshot
) => {

  const navigationService =
    inject(NavigationService);

  const router =
    inject(Router);

  const navigationCode =
    route.data['navigationCode'] as string;

  if (!navigationCode) {

    return router.createUrlTree([
      '/dashboard'
    ]);
  }

  /*
   * Navigation was already loaded either:
   *
   * 1. From sessionStorage after Ctrl+R
   * 2. Earlier during this Angular session
   */
  if (
    navigationService.hasNavigationLoaded()
  ) {

    const permission =
      navigationService.getPermission(
        navigationCode
      );

    return permission?.canView
      ? true
      : router.createUrlTree([
          '/dashboard'
        ]);
  }

  /*
   * Fresh login / fresh browser session:
   * navigation has not been loaded yet.
   *
   * Load SQL-backed permissions before
   * allowing the route to activate.
   */
  return navigationService
    .getNavigation()
    .pipe(

      map(() => {

        const permission =
          navigationService.getPermission(
            navigationCode
          );

        return permission?.canView
          ? true
          : router.createUrlTree([
              '/dashboard'
            ]);
      }),

      catchError(error => {

        console.error(
          'Unable to load navigation permissions:',
          error
        );

        return of(
          router.createUrlTree([
            '/dashboard'
          ])
        );
      })
    );
};