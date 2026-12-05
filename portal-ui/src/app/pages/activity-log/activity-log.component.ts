import { CommonModule } from '@angular/common';
import {
  Component,
  OnInit,
  TemplateRef,
  ViewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

import {
  GridColumn,
  IActivityLogEntry,
  IUsers,
} from '@interfaces';

import {
  ActivityLogService,
  UsersService,
} from '@services';

import { DataGridComponent } from
  'app/core/components/data-grid/data-grid.component';

import { AppDropdownComponent } from
  'app/core/components/app-dropdown/app-dropdown.component';

import { BreadcrumbComponent } from
  'app/core/components/breadcrumb/breadcrumb.component';

const KNOWN_ACTIONS = [
  'Created',
  'Updated',
  'Deleted',
  'Enabled',
  'Disabled',
  'Paused',
  'Resumed',
  'PasswordChanged',
  'Activated',
  'SignedOff',
  'Rejected',
  'Reset',
];

@Component({
  standalone: true,
  selector: 'app-activity-log',
  imports: [
    CommonModule,
    FormsModule,
    DataGridComponent,
    AppDropdownComponent,
    BreadcrumbComponent,
  ],
  templateUrl: './activity-log.component.html',
  styleUrl: './activity-log.component.css',
})
export class ActivityLogComponent implements OnInit {
  @ViewChild('userTemplate', { static: true })
  userTemplate!: TemplateRef<any>;

  @ViewChild('actionTemplate', { static: true })
  actionTemplate!: TemplateRef<any>;

  @ViewChild('entityTemplate', { static: true })
  entityTemplate!: TemplateRef<any>;

  @ViewChild('detailsTemplate', { static: true })
  detailsTemplate!: TemplateRef<any>;

  @ViewChild('whenTemplate', { static: true })
  whenTemplate!: TemplateRef<any>;

  columns: GridColumn[] = [];

  entries: IActivityLogEntry[] = [];

  loading = false;

  entityTypes: string[] = [];

  actions = KNOWN_ACTIONS;

  users: IUsers[] = [];

  filters: {
    entityType?: string;
    action?: string;
    userId?: string;
    fromDate?: string;
    toDate?: string;
  } = {};

  expandedRowId: number | null = null;

  identityTextAccessor = (option: string): string => option;

  userTextAccessor = (user: IUsers): string => user.userName;

  constructor(
    private activityLogService: ActivityLogService,
    private usersService: UsersService,
  ) {}

  ngOnInit(): void {
    this.setupColumns();
    this.load();

    this.activityLogService
      .getEntityTypes()
      .subscribe({
        next: (types) => {
          this.entityTypes = types || [];
        },
        error: () => {
          this.entityTypes = [];
        },
      });

    this.usersService
      .getAll()
      .subscribe({
        next: (users) => {
          this.users = users || [];
        },
        error: () => {
          this.users = [];
        },
      });
  }

  private setupColumns(): void {
    this.columns = [
      {
        field: 'createdOn',
        header: 'When',
        sortable: true,
        cellTemplate: this.whenTemplate,
      },
      {
        field: 'userName',
        header: 'User',
        sortable: true,
        cellTemplate: this.userTemplate,
      },
      {
        field: 'action',
        header: 'Action',
        sortable: true,
        cellTemplate: this.actionTemplate,
      },
      {
        field: 'entityType',
        header: 'Entity Type',
        sortable: true,
      },
      {
        field: 'entityName',
        header: 'Entity',
        sortable: true,
        cellTemplate: this.entityTemplate,
      },
      {
        field: 'details',
        header: 'Details',
        cellTemplate: this.detailsTemplate,
      },
    ];
  }

  load(): void {
    this.loading = true;
    this.expandedRowId = null;

    this.activityLogService
      .getPaged({
        entityType: this.filters.entityType,
        action: this.filters.action,
        userId: this.filters.userId,
        fromDate: this.filters.fromDate,
        toDate: this.filters.toDate,
        pageNumber: 1,
        pageSize: 500,
      })
      .subscribe({
        next: (response) => {
          this.entries = response?.items || [];
          this.loading = false;
        },
        error: () => {
          this.entries = [];
          this.loading = false;
        },
      });
  }

  clearFilters(): void {
    this.filters = {};
    this.expandedRowId = null;
    this.load();
  }

  toggleExpand(row: IActivityLogEntry): void {
    this.expandedRowId =
      this.expandedRowId === row.activityLogId
        ? null
        : row.activityLogId;
  }

  actionBadgeClass(action: string): string {
    switch ((action || '').toLowerCase()) {
      case 'created':
      case 'enabled':
      case 'resumed':
      case 'activated':
      case 'signedoff':
        return 'bg-success';

      case 'deleted':
      case 'disabled':
      case 'paused':
      case 'rejected':
      case 'reset':
        return 'bg-danger';

      case 'updated':
      case 'passwordchanged':
        return 'bg-primary';

      default:
        return 'bg-secondary';
    }
  }

  parsedDetails(
    details?: string,
  ): { label: string; value: string }[] {
    if (!details) {
      return [];
    }

    try {
      const parsed = JSON.parse(details);

      if (Array.isArray(parsed?.changes)) {
        return parsed.changes.map((change: any) => ({
          label: change.field,
          value:
            `${change.old ?? '—'} → ${change.new ?? '—'}`,
        }));
      }

      return Object.entries(parsed).map(
        ([key, value]) => ({
          label: key,
          value: String(value ?? '—'),
        }),
      );
    } catch {
      return [];
    }
  }

  openActivityLogHelp(): void {
    alert('Activity Log');
  }
}