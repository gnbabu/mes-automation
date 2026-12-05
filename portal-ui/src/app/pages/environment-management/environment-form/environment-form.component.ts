import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import {
  AuthService,
  CommonToasterService,
  EnvironmentService,
  NavigationService
} from '@services';
import { IEnvironmentRequestDto, IEnvironmentModel, INavigation } from '@interfaces';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

@Component({
  standalone: true,
  selector: 'app-environment-form',
  imports: [CommonModule, FormsModule, AppDropdownComponent,BreadcrumbComponent],
  templateUrl: './environment-form.component.html',
  styleUrl: './environment-form.component.css',
})
export class EnvironmentFormComponent implements OnInit {
  model: IEnvironmentRequestDto = {
    environmentName: '',
    description: '',
    isActive: true,
    createdBy: '',
    environmentUrl: '',
    requiresAuthentication: true,
    enableSso: false,
    headerColorStart: '#5c3c9e',
    headerColorEnd: '#7c4dff'
  };

  // Options are plain booleans, not objects - textAccessor here just labels each one.
  activeStatusOptions = [true, false];
  activeStatusLabel = (isActive: boolean) => (isActive ? 'Active' : 'Inactive');

  permission?: INavigation;
  isEdit = false;
  environmentId!: number;
  isSaving = false;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private envService: EnvironmentService,
    private authService: AuthService,
    private toaster: CommonToasterService,
    private navigationService: NavigationService
  ) {}

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'ENVIRONMENT_MANAGEMENT'
      );

    const id =
      this.route.snapshot.paramMap.get('id');

    this.isEdit = !!id;

    const hasPermission =
      this.isEdit
        ? this.permission?.canEdit
        : this.permission?.canCreate;

    if (!hasPermission) {

      this.toaster.error(
        'You do not have permission to access this page.'
      );

      this.router.navigate([
        '/environment-management'
      ]);

      return;
    }

    if (id) {
      this.environmentId = +id;
      this.loadEnvironment();
    }
  }

  loadEnvironment(): void {
    this.envService.getById(this.environmentId).subscribe({
      next: (env: IEnvironmentModel) => {
        this.model = {
          environmentId: env.environmentId,
          environmentName: env.environmentName,
          description: env.description,
          isActive: env.isActive,
          createdBy: env.createdBy,
          environmentUrl: env.environmentUrl ?? '',
          requiresAuthentication: env.requiresAuthentication,
          enableSso: env.enableSso,
          headerColorStart: env.headerColorStart ?? '#5c3c9e',
          headerColorEnd: env.headerColorEnd ?? '#7c4dff',
        };
      },
      error: (err) => {
        console.error('Failed to load environment:', err);
        this.toaster.error(
          err?.error?.message ?? err?.error ?? 'Environment not found.'
        );
        this.router.navigate(['/environment-management']);
      },
    });
  }

  save(): void {
    const hasPermission =
      this.isEdit
        ? this.permission?.canEdit
        : this.permission?.canCreate;

    if (
      !hasPermission ||
      this.isInvalid ||
      this.isSaving
    ) {
      return;
    }

    this.model.createdBy =
      this.authService.getLoggedInUserId();

    this.isSaving = true;

    const isNewEnvironment =
      !this.isEdit;

    const request$ =
      this.isEdit
        ? this.envService.update(this.model)
        : this.envService.create(this.model);

    request$.subscribe({
      next: () => {
        this.toaster.success(
          `Environment ${isNewEnvironment ? 'created' : 'updated'} successfully`,
        );

        this.router.navigate(['/environment-management']);
      },
      error: (err) => {
        console.error('Failed to save environment:', err);
        this.isSaving = false;
        this.toaster.error(
          err?.error?.message ?? err?.error ?? 'Failed to save environment.'
        );
      },
    });
  }

  cancel(): void {
    this.router.navigate(['/environment-management']);
  }

  // Authentication Required and Enable SSO are mutually exclusive - checking one
  // unchecks the other, since a manual username/password login and "no login screen at
  // all" can't both be true for the same environment.
  onRequiresAuthenticationChange(requiresAuthentication: boolean): void {
    if (requiresAuthentication) {
      this.model.enableSso = false;
    }
  }

  onEnableSsoChange(enableSso: boolean): void {
    if (enableSso) {
      this.model.requiresAuthentication = false;
    }
  }

  get isInvalid(): boolean {
    return !this.model.environmentName?.trim();
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Environment Management Help');
  }
}
