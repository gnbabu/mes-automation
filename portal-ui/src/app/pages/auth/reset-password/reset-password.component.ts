import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import {
  ActivatedRoute,
  Router,
} from '@angular/router';
import { AuthService } from '@services';
import { ToastrService } from 'ngx-toastr';
import { finalize } from 'rxjs/operators';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
  ],
  templateUrl: './reset-password.component.html',
  styleUrl: './reset-password.component.css',
})
export class ResetPasswordComponent
  implements OnInit {

  token = '';
  loading = false;
  form: FormGroup;

  constructor(
    private route: ActivatedRoute,
    private fb: FormBuilder,
    private authService: AuthService,
    private toaster: ToastrService,
    private router: Router
  ) {
    this.form = this.fb.group({
      newPassword: [
        '',
        [
          Validators.required,
          Validators.minLength(8),
        ],
      ],
      confirmPassword: [
        '',
        Validators.required,
      ],
    });
  }

  ngOnInit(): void {

    this.token =
      this.route.snapshot
        .queryParamMap
        .get('token') ?? '';

    if (!this.token) {

      this.toaster.error(
        'Invalid or missing reset token'
      );

      this.router.navigate(
        ['/login'],
        {
          replaceUrl: true,
        }
      );
    }
  }

  submit(): void {

    if (this.form.invalid) {

      this.form.markAllAsTouched();

      return;
    }

    const newPassword =
      this.form.controls['newPassword'].value;

    const confirmPassword =
      this.form.controls['confirmPassword'].value;

    if (newPassword !== confirmPassword) {

      this.toaster.error(
        'Passwords do not match'
      );

      return;
    }

    this.loading = true;

    this.authService
      .resetPassword({
        token: this.token,
        newPassword,
      })
      .pipe(
        finalize(() => {
          this.loading = false;
        })
      )
      .subscribe({

        next: (response) => {

          this.toaster.success(
            response.message ??
              'Password reset successfully'
          );

          this.router.navigate(
            ['/login'],
            {
              replaceUrl: true,
            }
          );
        },

        error: (error) => {

          this.toaster.error(
            error?.error?.message ??
              'Reset link expired or invalid'
          );
        },

      });
  }

  backToLogin(): void {

    this.router.navigate(
      ['/login'],
      {
        replaceUrl: true,
      }
    );
  }
}