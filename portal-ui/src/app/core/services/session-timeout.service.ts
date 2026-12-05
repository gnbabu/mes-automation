import { Injectable } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';

import { environment } from '../../../environments/environment';

import { AuthService } from './auth.service';

import {
  SessionTimeoutComponent
} from '../../common-modals/session-timeout/session-timeout.component';

@Injectable({
  providedIn: 'root'
})
export class SessionTimeoutService {

  private timeoutMinutes =
    environment.sessionTimeoutMinutes;

  private warningMinutes =
    environment.sessionWarningMinutes;

  private dialogOpen = false;

  private timeoutHandle: any;
  private warningHandle: any;

  constructor(
    private dialog: MatDialog,
    private authService: AuthService
  ) { }

  startWatching(): void {

    this.resetTimer();

    [
      'mousemove',
      'mousedown',
      'click',
      'scroll',
      'keypress',
      'touchstart'
    ].forEach(event => {

      window.addEventListener(
        event,
        () => {

          if (this.dialogOpen) {
            return;
          }

          this.resetTimer();
        }
      );
    });
  }

  private resetTimer(): void {

    clearTimeout(
      this.timeoutHandle
    );

    clearTimeout(
      this.warningHandle
    );

    // Show warning before the final timeout.
    this.warningHandle =
      setTimeout(
        () => {
          this.showWarning();
        },
        (
          this.timeoutMinutes -
          this.warningMinutes
        ) * 60 * 1000
      );

    // Perform the actual logout after
    // the configured inactivity timeout.
    this.timeoutHandle =
      setTimeout(
        () => {
          this.logout();
        },
        this.timeoutMinutes *
          60 *
          1000
      );
  }

  private showWarning(): void {

    clearTimeout(
      this.timeoutHandle
    );

    if (this.dialogOpen) {
      return;
    }

    this.dialogOpen = true;

    const dialogRef =
      this.dialog.open(
        SessionTimeoutComponent,
        {
          width: '500px',

          disableClose: true,

          data: {
            countdownSeconds:
              this.warningMinutes *
              60
          }
        }
      );

    dialogRef
      .afterClosed()
      .subscribe(result => {

        this.dialogOpen = false;

        if (result === 'continue') {

          this.resetTimer();

          return;
        }

        if (result === 'logout') {

          this.logout();
        }
      });
  }

  logout(): void {

    clearTimeout(
      this.timeoutHandle
    );

    clearTimeout(
      this.warningHandle
    );

    this.dialog.closeAll();

    this.dialogOpen = false;

    // All logout behavior is centralized
    // inside AuthService.
    //
    // Local account:
    //   clears Portal session → /login
    //
    // SSO account:
    //   clears Portal session
    //   → MSAL logout
    //   → /auth/callback
    //   → /login
    this.authService.logout();
  }
}