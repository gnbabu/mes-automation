import {
  Component,
  OnInit
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';

import {
  MsalService
} from '@azure/msal-angular';

import {
  AccountInfo
} from '@azure/msal-browser';

import {
  AuthService,
  CommonToasterService
} from '@services';

import {
  environment
} from '../../../../environments/environment';

@Component({
  selector: 'app-sso-callback',
  standalone: true,
  imports: [
    CommonModule
  ],
  templateUrl: './sso-callback.component.html',
  styleUrls: ['./sso-callback.component.css'],
})
export class SsoCallbackComponent
  implements OnInit {

  constructor(
    private msalService: MsalService,
    private authService: AuthService,
    private router: Router,
    private toaster: CommonToasterService
  ) { }

  ngOnInit(): void {

    console.log(
      '[SSO] Callback loaded:',
      window.location.href
    );

    this.msalService
      .handleRedirectObservable({
        navigateToLoginRequestUrl: false
      })
      .subscribe({
        next: (result) => {

          console.log(
            '[SSO] Redirect result:',
            result
          );

          // ------------------------------------------------
          // Logout callback
          // ------------------------------------------------

          if (!result) {

            const accounts =
              this.msalService.instance.getAllAccounts();

            if (accounts.length === 0) {

              console.log(
                '[SSO] Logout completed.'
              );

              this.router.navigate(
                ['/login'],
                {
                  replaceUrl: true
                }
              );

              return;
            }
          }

          // ------------------------------------------------
          // Login callback
          // ------------------------------------------------

          let account =
            result?.account ??
            this.msalService.instance
              .getActiveAccount();

          if (!account) {

            const accounts =
              this.msalService.instance
                .getAllAccounts();

            if (accounts.length === 1) {
              account =
                accounts[0];
            }
          }

          if (!account) {

            console.error(
              '[SSO] No Microsoft account available after redirect.'
            );

            this.router.navigate(
              ['/login'],
              {
                replaceUrl: true
              }
            );

            return;
          }

          this.msalService.instance
            .setActiveAccount(account);

          console.log(
            '[SSO] Active account:',
            account.username
          );

          this.acquireApiToken(
            account
          );
        },

        error: (error) => {

          console.error(
            '[SSO] Redirect processing failed:',
            error
          );

          this.toaster.error(
            'Microsoft sign-in could not be completed.'
          );
        }
      });
  }

  backToLogin(): void {

    localStorage.removeItem(
      'token'
    );

    localStorage.removeItem(
      'currentUser'
    );

    sessionStorage.removeItem(
      'automationPortal.navigation'
    );

    this.router.navigate(
      ['/login'],
      {
        replaceUrl: true
      }
    );
  }

  private acquireApiToken(
    account: AccountInfo
  ): void {

    console.log(
      '[SSO] Acquiring Automation API token...'
    );

    this.msalService
      .acquireTokenSilent({
        account,
        scopes: [
          environment.apiScope
        ]
      })
      .subscribe({
        next: (tokenResult) => {

          console.log(
            '[SSO] Automation API access token acquired.'
          );

          if (!tokenResult.accessToken) {

            console.error(
              '[SSO] Access token was empty.'
            );

            return;
          }

          this.completePortalLogin(
            tokenResult.accessToken
          );
        },

        error: (error) => {

          console.error(
            '[SSO] API token acquisition failed:',
            error
          );

          this.toaster.error(
            'Unable to authorize access to the Automation Portal.'
          );
        }
      });
  }

  private completePortalLogin(
    entraAccessToken: string
  ): void {

    console.log(
      '[SSO] Calling Automation API...'
    );

    this.authService
      .ssoLogin(
        entraAccessToken
      )
      .subscribe({
        next: () => {

          console.log(
            '[SSO] Portal authentication completed.'
          );

          this.toaster.success(
            'SSO login successful!'
          );

          this.router.navigate(
            ['/dashboard'],
            {
              replaceUrl: true
            }
          );
        },

        error: (error) => {

          console.error(
            '[SSO] Automation API login failed:',
            error
          );

          this.toaster.error(
            error?.error?.message ??
            'Unable to sign in to the Automation Portal.'
          );
        }
      });
  }
}