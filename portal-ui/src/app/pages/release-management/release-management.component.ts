import { CommonModule } from '@angular/common';
import {
  Component,
  OnDestroy,
  OnInit,
  ViewChild,
  TemplateRef
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import {
  IEnvironmentModel,
  IReleaseModel,
  GridColumn,
  INavigation
} from '@interfaces';
import {
  AuthService,
  CommonToasterService,
  ReleaseManagementService,
  NavigationService
} from '@services';
import { pairBadgeTextColor } from 'app/core/utils/badge-class.util';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';
import { DataGridComponent } from 'app/core/components/data-grid/data-grid.component';

@Component({
  selector: 'app-release-management',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    AppDropdownComponent,
    BreadcrumbComponent,
    DataGridComponent
  ],
  templateUrl: './release-management.component.html',
  styleUrl: './release-management.component.css',
})
export class ReleaseManagementComponent implements OnInit, OnDestroy {
  releases: IReleaseModel[] = [];
  columns: GridColumn[] = [];
  environments: IEnvironmentModel[] = [];
  viewMode: 'card' | 'list' = 'card';
  permission?: INavigation;

  // filters - null (not '') so both line up directly with AppDropdownComponent's own
  // "nothing selected" placeholder convention; the existing `!this.environmentFilter`/
  // `!this.statusFilter` filtering checks below treat null and '' identically, so this
  // is not a behavior change.
  search = '';
  environmentFilter: string | null = null;
  statusFilter: string | null = null;
  statusFilterOptions = ['Draft', 'Active', 'Completed', 'Rejected'];
  // Options here are plain strings, not objects - AppDropdownComponent's default
  // textAccessor ('name') would look up a `.name` field that doesn't exist on a
  // string, so this just returns the option itself.
  identityTextAccessor = (opt: string) => opt;

  loading = false;

  @ViewChild('releaseNameTemplate', { static: true })
  releaseNameTemplate!: TemplateRef<any>;

  @ViewChild('environmentTemplate', { static: true })
  environmentTemplate!: TemplateRef<any>;

  @ViewChild('readinessTemplate', { static: true })
  readinessTemplate!: TemplateRef<any>;

  @ViewChild('assignedTemplate', { static: true })
  assignedTemplate!: TemplateRef<any>;

  @ViewChild('statusTemplate', { static: true })
  statusTemplate!: TemplateRef<any>;

  @ViewChild('actionsTemplate', { static: true })
  actionsTemplate!: TemplateRef<any>;

  // Auto-refresh: keeps DLL readiness badges / test summaries live across all cards
  // without requiring a manual "Refresh" click (mirrors test-case-execution-panel's
  // pattern). dllFileCount/folderReady is a cheap, non-reflective file count, so no
  // lifecycle-based pausing is needed here (unlike the Details page's readiness check).
  private refreshInterval: any = null;
  private readonly refreshSeconds = 10;
  isUserPerformingAction = false;

  constructor(
    private releaseManagementService: ReleaseManagementService,
    private toaster: CommonToasterService,
    private authService: AuthService,
    private navigationService: NavigationService
  ) {}

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'RELEASE_MANAGEMENT'
      );

    this.setupColumns();
    this.loadEnvironments();
    this.loadReleases();
    this.startAutoRefresh();
  }

  ngOnDestroy(): void {
    this.stopAutoRefresh();
  }

  startAutoRefresh(): void {
    this.refreshInterval = setInterval(() => {
      if (this.isUserPerformingAction) {
        return;
      }
      this.loadReleases(true);
    }, this.refreshSeconds * 1000);
  }

  stopAutoRefresh(): void {
    if (this.refreshInterval) {
      clearInterval(this.refreshInterval);
      this.refreshInterval = null;
    }
  }

  loadEnvironments(): void {

    this.releaseManagementService
      .getEnvironments()
      .subscribe({
        next: res => {

          this.environments =
            res || [];
        },

        error: () => {

          this.environments = [];

          this.toaster.error(
            'Unable to load environments.'
          );
        }
      });
  }

  private setupColumns(): void {

    this.columns = [
      {
        field: 'releaseName',
        header: 'Release Name',
        sortable: true,
        cellTemplate: this.releaseNameTemplate
      },
      {
        field: 'releaseId',
        header: 'Release ID',
        sortable: true
      },
      {
        field: 'version',
        header: 'Version',
        sortable: true
      },
      {
        field: 'environmentName',
        header: 'Environment',
        sortable: true,
        cellTemplate: this.environmentTemplate
      },
      {
        field: 'folderReady',
        header: 'Readiness',
        cellTemplate: this.readinessTemplate
      },
      {
        field: 'totalDiscoveredTests',
        header: 'Tests',
        sortable: true
      },
      {
        field: 'totalTests',
        header: 'Assigned',
        cellTemplate: this.assignedTemplate
      },
      {
        field: 'releaseLifecycle',
        header: 'Status',
        sortable: true,
        cellTemplate: this.statusTemplate
      },
      {
        field: 'createdBy',
        header: 'Created By',
        sortable: true
      },
      {
        field: 'createdOn',
        header: 'Created On',
        type: 'date',
        sortable: true
      },
      {
        field: 'releaseId',
        header: 'Actions',
        width: '275px',
        cellTemplate: this.actionsTemplate
      }
    ];
  }


  // `silent` skips the loading spinner — used by the background auto-refresh tick so
  // it doesn't flicker the list every 10s; the manual Refresh button still shows it.
  loadReleases(
    silent = false
  ): void {

    if (!silent) {
      this.loading = true;
    }

    this.releaseManagementService
      .getAll()
      .subscribe({
        next: res => {

          this.releases =
            res || [];

          this.loading = false;
        },

        error: () => {

          if (!silent) {
            this.releases = [];
          }

          this.loading = false;

          if (!silent) {
            this.toaster.error(
              'Unable to load releases.'
            );
          }
        }
      });
  }

  refresh(): void {
    this.loadReleases();
    this.toaster.info('Releases refreshed');
  }

  // Soft delete / reactivate: toggles IsActive without touching Name/Version/Environment,
  // so it works regardless of lifecycle stage (unlike identity edits, which lock post-Draft).
  toggle(
    r: IReleaseModel
  ): void {

    if (!this.permission?.canEdit) {
      return;
    }

    const user =
      this.authService
        .getLoggedInUser();

    if (!user?.userId) {

      this.toaster.error(
        'Unable to identify the logged-in user.'
      );

      return;
    }

    this.isUserPerformingAction = true;

    const isDisabling =
      r.isActive;

    const newStatus =
      !r.isActive;

    this.releaseManagementService
      .toggleStatus(
        r.releaseId,
        newStatus,
        user.userId
      )
      .subscribe({
        next: () => {

          this.isUserPerformingAction =
            false;

          this.loadReleases(true);

          this.toaster.success(
            `Release ${
              isDisabling
                ? 'deactivated'
                : 'activated'
            } successfully`
          );
        },

        error: () => {

          this.isUserPerformingAction =
            false;

          this.toaster.error(
            'Unable to update release status.'
          );
        }
      });
  }

  // Permanently delete a release regardless of lifecycle/status.
  delete(
    r: IReleaseModel
  ): void {

    if (!this.permission?.canDelete) {
      return;
    }

    if (
      !confirm(
        `Permanently delete release "${r.releaseName}" (${r.version})?`
      )
    ) {
      return;
    }

    const user =
      this.authService
        .getLoggedInUser();

    if (!user?.userId) {
      this.toaster.error(
        'Unable to identify the logged-in user.'
      );
      return;
    }

    this.isUserPerformingAction = true;

    this.releaseManagementService
      .deleteRelease(
        r.releaseId,
        user.userId
      )
      .subscribe({
        next: () => {

          this.isUserPerformingAction = false;

          this.toaster.success(
            'Release deleted successfully'
          );

          this.loadReleases();
        },

        error: () => {

          this.isUserPerformingAction = false;

          this.toaster.error(
            'Unable to delete the release.'
          );
        }
      });
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Test Case Execution Panel');
  }

  get filteredReleases(): IReleaseModel[] {
    const term = this.search.trim().toLowerCase();
    return this.releases.filter((r) => {
      const matchesTerm =
        !term ||
        r.releaseName?.toLowerCase().includes(term) ||
        r.version?.toLowerCase().includes(term);
      const matchesEnv =
        !this.environmentFilter || r.environmentName === this.environmentFilter;
      const matchesStatus =
        !this.statusFilter || r.releaseLifecycle === this.statusFilter;
      return matchesTerm && matchesEnv && matchesStatus;
    });
  }

  statusPillClass(lifecycle: string): string {
    switch ((lifecycle || '').toLowerCase()) {
      case 'active':
        return pairBadgeTextColor('bg-success');
      case 'completed':
        return pairBadgeTextColor('bg-primary');
      case 'rejected':
        return pairBadgeTextColor('bg-danger');
      case 'draft':
        return pairBadgeTextColor('bg-secondary');
      default:
        return pairBadgeTextColor('bg-info');
    }
  }

  signOffPillClass(status: string): string {
    switch ((status || '').toLowerCase()) {
      case 'approved':
        return pairBadgeTextColor('bg-success');
      case 'rejected':
        return pairBadgeTextColor('bg-danger');
      default:
        return pairBadgeTextColor('bg-secondary');
    }
  }

  getLifecycleClass(status: string): string {

    switch (status?.toLowerCase()) {

      case 'active':
        return 'lifecycle-active';

      case 'draft':
        return 'lifecycle-draft';

      case 'completed':
        return 'lifecycle-completed';

      case 'rejected':
        return 'lifecycle-rejected';

      default:
        return '';
    }
  }

  getReleaseHeaderGradient(
    release: IReleaseModel
  ): string {

    const start =
      release.headerColorStart ||
      '#5c3c9e';

    const end =
      release.headerColorEnd ||
      '#7c4dff';

    return `linear-gradient(135deg, ${start}, ${end})`;
  }
}
