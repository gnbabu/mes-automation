import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { IEnvironmentModel, IEnvironmentRequestDto, INavigation } from '@interfaces';
import {
  CommonToasterService,
  ConfirmService,
  EnvironmentService,
  NavigationService
} from '@services';
import { pairBadgeTextColor } from 'app/core/utils/badge-class.util';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';
import { Router } from '@angular/router';

@Component({
  selector: 'app-environment-management',
  imports: [CommonModule, FormsModule, RouterModule, AppDropdownComponent, BreadcrumbComponent],
  templateUrl: './environment-management.component.html',
  styleUrl: './environment-management.component.css',
})
export class EnvironmentManagementComponent implements OnInit {

  environments: IEnvironmentModel[] = [];
  themes = ['green', 'orange', 'blue', 'purple', 'teal'];
  loading = false;
  permission?: INavigation;

  // Search (name/description) + status filter, same pattern already used by
  // release-management.component.ts's own filtering.
  search = '';
  statusFilter: 'All' | 'Active' | 'Inactive' = 'All';
  statusFilterOptions: Array<'All' | 'Active' | 'Inactive'> = [
    'All',
    'Active',
    'Inactive',
  ];
  // Options here are plain strings, not objects - AppDropdownComponent's default
  // textAccessor ('name') would look up a `.name` field that doesn't exist on a
  // string, so this just returns the option itself.
  identityTextAccessor = (opt: string) => opt;

  // Exposed to the template so the Active/Inactive status pill pairs its bg-* class with
  // legible text color, same fix already applied everywhere else in the app this session.
  pairBadgeTextColor = pairBadgeTextColor;

  constructor(
    private envService: EnvironmentService,
    private toaster: CommonToasterService,
    private confirmService: ConfirmService,
    private router: Router,
    private navigationService: NavigationService
  ) { }

  ngOnInit(): void {
    this.permission =
      this.navigationService.getPermission(
        'ENVIRONMENT_MANAGEMENT'
      );
    this.loadEnvironments();
  }

  loadEnvironments(): void {
    this.loading = true;
    this.envService.getAll().subscribe({
      next: (res) => {
        this.environments = res || [];
        this.loading = false;
      },
      error: (err) => {
        console.error('Failed to load environments:', err);
        this.loading = false;
        this.toaster.error(
          err?.error?.message ?? err?.error ?? 'Failed to load environments.'
        );
      },
    });
  }

  get filteredEnvironments(): IEnvironmentModel[] {
    const term = this.search.trim().toLowerCase();
    return this.environments.filter((env) => {
      const matchesSearch =
        !term ||
        env.environmentName?.toLowerCase().includes(term) ||
        env.description?.toLowerCase().includes(term);

      const matchesStatus =
        this.statusFilter === 'All' ||
        (this.statusFilter === 'Active' && env.isActive) ||
        (this.statusFilter === 'Inactive' && !env.isActive);

      return matchesSearch && matchesStatus;
    });
  }

  getTheme(name: string): string {
    let hash = 0;
    for (let i = 0; i < name.length; i++) {
      hash += name.charCodeAt(i);
    }
    return this.themes[hash % this.themes.length];
  }

  toggle(env: IEnvironmentModel): void {

    if (!this.permission?.canEdit) {
      return;
    }
    const isDisabling = env.isActive;

    // Disable goes through softDelete() (previously dead code - the toggle always called
    // the generic update() for both directions) so "disable" and "edit name/description"
    // are two distinct, clearly-named server actions instead of one overloaded update()
    // call. Re-enabling still has to go through update() - there's no "un-soft-delete"
    // endpoint.
    const request$ = isDisabling
      ? this.envService.softDelete(env.environmentId)
      : this.envService.update({
        environmentId: env.environmentId,
        environmentName: env.environmentName,
        description: env.description,
        createdBy: env.createdBy,
        isActive: true,
        headerColorStart: env.headerColorStart,
        headerColorEnd: env.headerColorEnd
      } as IEnvironmentRequestDto);

    request$.subscribe({
      next: () => {
        env.isActive = !env.isActive;
        this.toaster.success(
          `Environment ${isDisabling ? 'inactivated' : 'activated'} successfully`,
        );
      },
      error: (err) => {
        console.error('Failed to toggle environment:', err);
        this.toaster.error(
          err?.error?.message ?? err?.error ?? 'Failed to update environment status.'
        );
      },
    });
  }

  async delete(env: IEnvironmentModel): Promise<void> {

    if (!this.permission?.canDelete) {
      return;
    }

    if (env.releaseCount > 0) {
      this.toaster.error(
        `"${env.environmentName}" is used by ${env.releaseCount} release(s) and cannot be permanently deleted. Disable it instead.`
      );
      return;
    }

    const confirmed = await this.confirmService.confirm(
      'Delete Environment',
      `Permanently delete "${env.environmentName}"? This cannot be undone.`
    );
    if (!confirmed) return;

    this.envService.hardDelete(env.environmentId).subscribe({
      next: () => {
        this.toaster.success('Environment deleted successfully');
        this.loadEnvironments();
      },
      error: (err) => {
        console.error('Failed to delete environment:', err);
        this.toaster.error(
          err?.error?.message ?? err?.error ?? 'Failed to delete environment.'
        );
      },
    });
  }

  openEnvironmentHelp(): void {

    this.router.navigate(
      ['/help/user-guide'],
      {
        queryParams: {
          section: 'environment-management'
        }
      }
    );

  }
}
