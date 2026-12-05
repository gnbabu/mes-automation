import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import {
  ITimeZone,
  IUsers,
  INavigation
} from '@interfaces';

import {
  AuthService,
  UsersService,
  CommonToasterService,
  NavigationService
} from '@services';

import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    AppDropdownComponent,
    BreadcrumbComponent
  ],
  templateUrl: './settings.component.html',
  styleUrl: './settings.component.css',
})
export class SettingsComponent implements OnInit {

  user!: IUsers;

  changePassword = {
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  };

  permission?: INavigation;

  passwordStrength: 'Weak' | 'Medium' | 'Strong' = 'Weak';
  passwordStrengthMessage = '';
  passwordStrengthClass = '';
  passwordStrengthPercent = 0;

  showPasswordForm = false;

  showProfileForm = false;

  timeZones: ITimeZone[] = [];

  profilePhotoUrl?: string;

  profileEdit: {
    photo?: string;
    firstName?: string;
    lastName?: string;
    phoneNumber?: string;
    timeZone?: number;
  } = {};

  selectedProfilePhoto?: File;

  constructor(
    private authService: AuthService,
    private usersService: UsersService,
    private toaster: CommonToasterService,
    private navigationService: NavigationService
  ) { }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'SETTINGS'
      );

    this.loadUserDetails();
    this.loadTimeZones();
  }

  get fullName(): string {
    return `${this.user?.firstName ?? ''} ${this.user?.lastName ?? ''}`.trim();
  }

  loadTimeZones(): void {
    this.usersService.getTimeZones().subscribe({
      next: (data) => (this.timeZones = data),
      error: (err) =>
        console.error('Error loading time zones:', err),
    });
  }

  checkPasswordStrength(password: string): void {

    if (!password) {
      this.passwordStrength = 'Weak';
      this.passwordStrengthMessage = '';
      this.passwordStrengthClass = '';
      this.passwordStrengthPercent = 0;
      return;
    }

    let strength = 0;

    if (password.length >= 8) {
      strength++;
    }

    if (/[A-Z]/.test(password)) {
      strength++;
    }

    if (/[a-z]/.test(password)) {
      strength++;
    }

    if (/[0-9]/.test(password)) {
      strength++;
    }

    if (/[^A-Za-z0-9]/.test(password)) {
      strength++;
    }

    if (strength === 5) {

      this.passwordStrength = 'Strong';
      this.passwordStrengthMessage = 'Strong';
      this.passwordStrengthClass = 'text-success';
      this.passwordStrengthPercent = 100;

    } else if (strength >= 3) {

      this.passwordStrength = 'Medium';
      this.passwordStrengthMessage = 'Medium';
      this.passwordStrengthClass = 'text-warning';
      this.passwordStrengthPercent = 50;

    } else {

      this.passwordStrength = 'Weak';
      this.passwordStrengthMessage = 'Weak';
      this.passwordStrengthClass = 'text-danger';
      this.passwordStrengthPercent = 25;

    }
  }

  loadUserDetails(): void {
    const userId =
      this.authService.getLoggedInUserGuid();

    this.usersService
      .getUserByIdNew(userId)
      .subscribe({
        next: (data) => {

          this.user = data;

          this.loadUserPhoto();

          this.resetProfileEdit();

          this.authService.setCurrentUserNew(data);
        }
      });
  }

  private loadUserPhoto(): void {

    if (!this.user?.photoDocumentId) {
      return;
    }

    this.usersService
      .getUserPhotoNew(this.user.userId!)
      .subscribe({
        next: (blob) => {

          this.profilePhotoUrl =
            URL.createObjectURL(blob);

        },
        error: () => {

          this.profilePhotoUrl =
            undefined;

        }
      });
  }

  private resetProfileEdit(): void {

    this.profileEdit = {
      photo: undefined,
      firstName: this.user?.firstName,
      lastName: this.user?.lastName,
      phoneNumber: this.formatPhoneNumber(
        this.user?.phoneNumber ?? ''
      ),
      timeZone: this.user?.timeZoneId,
    };

  }

  onPhoneNumberInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const formatted =
      this.formatPhoneNumber(input.value);
    this.profileEdit.phoneNumber = formatted;
    input.value = formatted;
  }


  private formatPhoneNumber(value: string): string {
    const digits = value
      .replace(/\D/g, '')
      .slice(0, 10);

    if (digits.length <= 3) {
      return digits;
    }

    if (digits.length <= 6) {
      return `${digits.slice(0, 3)}-${digits.slice(3)}`;
    }

    return `${digits.slice(0, 3)}-${digits.slice(3, 6)}-${digits.slice(6)}`;
  }


  toggleEditProfile(): void {

    if (
      !this.showProfileForm &&
      !this.permission?.canEdit
    ) {
      return;
    }

    this.showProfileForm =
      !this.showProfileForm;

    this.selectedProfilePhoto = undefined;

    if (this.showProfileForm) {
      this.resetProfileEdit();
    }
  }

  onProfilePhotoChange(event: Event): void {

    if (!this.permission?.canEdit) {
      return;
    }

    const input =
      event.target as HTMLInputElement;

    if (!input.files?.length) {
      return;
    }

    const file = input.files[0];

    this.selectedProfilePhoto = file;

    const reader = new FileReader();

    reader.onload = () => {
      this.profileEdit.photo = reader.result as string;
    };

    reader.readAsDataURL(file);
  }

  getPhotoUrl(): string {

    return (
      this.profilePhotoUrl ??
      'assets/images/default-user.png'
    );
  }

  getProfileEditPhotoUrl(): string {

    return (
      this.profileEdit.photo ||
      this.profilePhotoUrl ||
      'assets/images/default-user.png'
    );

  }

  onSaveProfile(): void {

    if (!this.permission?.canEdit) {
      return;
    }

    const firstName =
      this.profileEdit.firstName?.trim() ?? '';

    const lastName =
      this.profileEdit.lastName?.trim() ?? '';

    const phoneNumber =
      this.profileEdit.phoneNumber?.trim() ?? '';

    if (!firstName) {
      this.toaster.error(
        'First Name is required'
      );
      return;
    }

    if (!lastName) {
      this.toaster.error(
        'Last Name is required'
      );
      return;
    }

    if (
      phoneNumber &&
      !/^\d{3}-\d{3}-\d{4}$/.test(phoneNumber)
    ) {
      this.toaster.error(
        'Phone Number must be in XXX-XXX-XXXX format'
      );
      return;
    }

    const formData = new FormData();

    formData.append(
      'firstName',
      firstName
    );

    formData.append(
      'lastName',
      lastName
    );

    if (this.selectedProfilePhoto) {
      formData.append(
        'photo',
        this.selectedProfilePhoto
      );
    }

    formData.append(
      'phoneNumber',
      phoneNumber
    );

    formData.append(
      'timeZone',
      this.profileEdit.timeZone?.toString() ?? ''
    );

    this.usersService
      .updateOwnProfile(formData)
      .subscribe({

        next: () => {

          this.toaster.success(
            'Profile updated successfully'
          );

          this.showProfileForm = false;

          this.selectedProfilePhoto = undefined;

          this.loadUserDetails();
        },

        error: (err) => {

          const message =
            err?.error?.message ||
            (typeof err?.error === 'string'
              ? err.error
              : 'Failed to update profile');

          this.toaster.error(message);

        }
      });
  }


  onUpdatePassword(): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.onChangePassword();

  }

  toggleChangePassword(): void {

    if (
      !this.showPasswordForm &&
      !this.permission?.canEdit
    ) {
      return;
    }

    this.showPasswordForm =
      !this.showPasswordForm;

    this.changePassword = {
      currentPassword: '',
      newPassword: '',
      confirmPassword: '',
    };

    this.passwordStrengthMessage = '';
    this.passwordStrengthClass = '';
    this.passwordStrengthPercent = 0;
  }

  onChangePassword(): void {

    if (!this.permission?.canEdit) {
      return;
    }

    if (
      !this.changePassword.currentPassword ||
      !this.changePassword.newPassword ||
      !this.changePassword.confirmPassword
    ) {
      this.toaster.error(
        'All password fields are required'
      );
      return;
    }

    if (
      !this.isPasswordValid(
        this.changePassword.newPassword
      )
    ) {
      this.toaster.error(
        'New password does not meet the password requirements'
      );
      return;
    }

    if (
      this.changePassword.newPassword !==
      this.changePassword.confirmPassword
    ) {
      this.toaster.error(
        'New Password and Confirm Password do not match'
      );
      return;
    }

    this.usersService
      .changePassword({
        oldPassword:
          this.changePassword.currentPassword,

        newPassword:
          this.changePassword.newPassword
      })
      .subscribe({

        next: () => {

          this.toaster.success(
            'Password updated successfully! Please login again'
          );

          this.showPasswordForm = false;

          this.changePassword = {
            currentPassword: '',
            newPassword: '',
            confirmPassword: '',
          };

          this.authService.logout();
        },

        error: (err) => {

          const message =
            err?.error?.message ||
            (typeof err?.error === 'string'
              ? err.error
              : 'Failed to change password');

          this.toaster.error(message);
        }
      });
  }

  hasMinimumLength(): boolean {
    return this.changePassword.newPassword.length >= 8;
  }

  hasUppercase(): boolean {
    return /[A-Z]/.test(
      this.changePassword.newPassword
    );
  }

  hasLowercase(): boolean {
    return /[a-z]/.test(
      this.changePassword.newPassword
    );
  }

  hasNumber(): boolean {
    return /[0-9]/.test(
      this.changePassword.newPassword
    );
  }

  hasSpecialCharacter(): boolean {
    return /[^A-Za-z0-9]/.test(
      this.changePassword.newPassword
    );
  }

  openEnvironmentHelp(): void {
    // Future:
    // Wiki, Modal, PDF, Video, etc.
    alert('User Settings Help');
  }

  private isPasswordValid(password: string): boolean {

    return (
      password.length >= 8 &&
      /[A-Z]/.test(password) &&
      /[a-z]/.test(password) &&
      /[0-9]/.test(password) &&
      /[^A-Za-z0-9]/.test(password)
    );
  }
}