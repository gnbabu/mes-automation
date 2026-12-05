import {
  Component,
  OnInit,
  OnDestroy,
  Inject
} from '@angular/core';

import {
  MatDialogRef,
  MAT_DIALOG_DATA
} from '@angular/material/dialog';

@Component({
  selector: 'app-session-timeout',
  standalone: true,
  templateUrl: './session-timeout.component.html',
  styleUrls: ['./session-timeout.component.css']
})
export class SessionTimeoutComponent implements OnInit, OnDestroy {

  countdown = 0;

  private intervalId: any;
  private expiresAt = 0;

  constructor(
    private dialogRef: MatDialogRef<SessionTimeoutComponent>,
    @Inject(MAT_DIALOG_DATA) public data: any
  ) { }

  get minutes(): string {
    return String(
      Math.floor(this.countdown / 60)
    ).padStart(2, '0');
  }

  get seconds(): string {
    return String(
      this.countdown % 60
    ).padStart(2, '0');
  }

  ngOnInit(): void {

    this.expiresAt =
      Date.now() +
      (this.data.countdownSeconds * 1000);

    this.updateCountdown();

    this.intervalId = setInterval(() => {

      this.updateCountdown();

    }, 1000);
  }

  ngOnDestroy(): void {

    clearInterval(this.intervalId);
  }

  continueSession(): void {

    this.dialogRef.close('continue');
  }

  logoutNow(): void {

    this.dialogRef.close('logout');
  }

  private updateCountdown(): void {

    const remainingSeconds =
      Math.floor(
        (this.expiresAt - Date.now()) / 1000
      );

    this.countdown =
      Math.max(0, remainingSeconds);

    if (remainingSeconds <= 0) {

      clearInterval(this.intervalId);

      this.dialogRef.close('logout');
    }
  }
}