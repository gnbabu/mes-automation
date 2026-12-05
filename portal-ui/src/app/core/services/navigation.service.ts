import { Injectable } from '@angular/core';
import { Observable, tap } from 'rxjs';

import { HttpService } from './http.service';

import {
  INavigation
} from '@interfaces';

@Injectable({
  providedIn: 'root'
})
export class NavigationService {

  static readonly STORAGE_KEY =
    'automationPortal.navigation';

  private navigationItems:
    INavigation[] = [];

  private navigationLoaded = false;

  constructor(
    private httpService: HttpService
  ) {
    this.restoreNavigation();
  }

  getNavigation(): Observable<INavigation[]> {

    return this.httpService
      .get<INavigation[]>('Navigation')
      .pipe(
        tap(response => {

          this.navigationItems =
            response ?? [];

          this.navigationLoaded = true;

          sessionStorage.setItem(
            NavigationService.STORAGE_KEY,
            JSON.stringify(
              this.navigationItems
            )
          );
        })
      );
  }

  getPermission(
    navigationCode: string
  ): INavigation | undefined {

    return this.navigationItems.find(
      x =>
        x.navigationCode ===
        navigationCode
    );
  }

  hasNavigationLoaded(): boolean {

    return this.navigationLoaded;
  }

  clearNavigation(): void {

    this.navigationItems = [];

    this.navigationLoaded = false;

    sessionStorage.removeItem(
      NavigationService.STORAGE_KEY
    );
  }

  private restoreNavigation(): void {

    const stored =
      sessionStorage.getItem(
        NavigationService.STORAGE_KEY
      );

    if (!stored) {
      return;
    }

    try {

      this.navigationItems =
        JSON.parse(stored) ?? [];

      this.navigationLoaded = true;

    } catch {

      this.navigationItems = [];
      this.navigationLoaded = false;

      sessionStorage.removeItem(
        NavigationService.STORAGE_KEY
      );
    }
  }
}