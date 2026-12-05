import {
  CommonModule
} from '@angular/common';

import {
  Component,
  OnInit,
  TemplateRef,
  ViewChild
} from '@angular/core';

import {
  ActivatedRoute,
  Router,
  RouterModule
} from '@angular/router';

import {
  GridColumn,
  IRecurringSchedule,
  INavigation
} from '@interfaces';

import {
  RecurringScheduleService,
  NavigationService
} from '@services';

import {
  BreadcrumbComponent
} from 'app/core/components/breadcrumb/breadcrumb.component';

import {
  DataGridComponent
} from 'app/core/components/data-grid/data-grid.component';

export interface IRecurringScheduleExecutionHistory {
  executionId: number;

  executionScheduleId: number;

  executionTypeId: number;
  executionTypeName: string;

  entityId: number;
  entityName?: string;

  permission?: INavigation;

  executionStatusId: number;
  executionStatusName: string;

  executionModeId: number;
  executionModeName: string;

  environmentId?: number;
  environmentName?: string;

  browser?: string;

  scheduledDateTime?: string;
  startedDateTime?: string;
  completedDateTime?: string;

  createdDateTime: string;
}

@Component({
  standalone: true,
  selector: 'app-recurring-schedule-history',
  imports: [
    CommonModule,
    RouterModule,
    DataGridComponent,
    BreadcrumbComponent
  ],
  templateUrl:
    './recurring-schedule-history.component.html',
  styleUrl:
    './recurring-schedule-history.component.css'
})
export class RecurringScheduleHistoryComponent
  implements OnInit {

  @ViewChild(
    'executionIdTemplate',
    {
      static: true
    }
  )
  executionIdTemplate!: TemplateRef<any>;

  @ViewChild(
    'scheduledDateTemplate',
    {
      static: true
    }
  )
  scheduledDateTemplate!: TemplateRef<any>;

  @ViewChild(
    'startedDateTemplate',
    {
      static: true
    }
  )
  startedDateTemplate!: TemplateRef<any>;

  @ViewChild(
    'completedDateTemplate',
    {
      static: true
    }
  )
  completedDateTemplate!: TemplateRef<any>;

  @ViewChild(
    'statusTemplate',
    {
      static: true
    }
  )
  statusTemplate!: TemplateRef<any>;

  @ViewChild(
    'durationTemplate',
    {
      static: true
    }
  )
  durationTemplate!: TemplateRef<any>;

  @ViewChild(
    'actionTemplate',
    {
      static: true
    }
  )
  actionTemplate!: TemplateRef<any>;

  columns: GridColumn[] = [];

  history:
    IRecurringScheduleExecutionHistory[] = [];

  schedule:
    IRecurringSchedule | null = null;

  scheduleId = 0;

  loading = false;
  permission?: INavigation;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private recurringScheduleService: RecurringScheduleService,    
    private navigationService: NavigationService
  ) {
  }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'RECURRING_SCHEDULES'
      );

    if (!this.permission?.canView) {

      this.router.navigate([
        '/recurring-schedules'
      ]);

      return;
    }

    this.scheduleId =
      Number(
        this.route.snapshot
          .paramMap
          .get('id')
      );

    if (
      !Number.isInteger(this.scheduleId) ||
      this.scheduleId <= 0
    ) {
      this.back();
      return;
    }

    this.setupColumns();
    this.load();
  }

  private setupColumns(): void {
    this.columns = [
      {
        field: 'executionId',
        header: 'Execution',
        sortable: true,
        cellTemplate:
          this.executionIdTemplate
      },
      {
        field: 'executionStatusName',
        header: 'Status',
        sortable: true,
        cellTemplate:
          this.statusTemplate
      },
      {
        field: 'scheduledDateTime',
        header: 'Scheduled',
        sortable: true,
        cellTemplate:
          this.scheduledDateTemplate
      },
      {
        field: 'startedDateTime',
        header: 'Started',
        sortable: true,
        cellTemplate:
          this.startedDateTemplate
      },
      {
        field: 'completedDateTime',
        header: 'Completed',
        sortable: true,
        cellTemplate:
          this.completedDateTemplate
      },
      {
        field: 'duration',
        header: 'Duration',
        sortable: false,
        cellTemplate:
          this.durationTemplate
      },
      {
        field: 'actions',
        header: 'Actions',
        sortable: false,
        cellTemplate:
          this.actionTemplate
      }
    ];
  }

  private load(): void {
    this.loading = true;

    /*
     * Load the schedule information and its generated
     * executions independently.
     */
    this.recurringScheduleService
      .getById(this.scheduleId)
      .subscribe({
        next: schedule => {
          this.schedule = schedule;
        },
        error: () => {
          this.schedule = null;
        }
      });

    this.recurringScheduleService
      .getExecutionHistory(
        this.scheduleId
      )
      .subscribe({
        next: history => {
          this.history =
            history ?? [];

          this.loading = false;
        },
        error: () => {
          this.history = [];
          this.loading = false;
        }
      });
  }

  get totalExecutions(): number {
    return this.history.length;
  }

  get completedCount(): number {
    return this.history.filter(
      execution =>
        this.isCompletedStatus(
          execution.executionStatusName
        )
    ).length;
  }

  get failedCount(): number {
    return this.history.filter(
      execution =>
        this.isFailedStatus(
          execution.executionStatusName
        )
    ).length;
  }

  get inProgressCount(): number {
    return this.history.filter(
      execution =>
        this.isInProgressStatus(
          execution.executionStatusName
        )
    ).length;
  }

  get recurrenceSummary(): string {
    if (!this.schedule) {
      return 'Not Available';
    }

    const schedule =
      this.schedule as any;

    const recurrenceType =
      schedule.scheduleTypeName ??
      schedule.recurrenceType ??
      'Unknown';

    if (recurrenceType === 'Interval') {
      const intervalValue =
        schedule.intervalValue ?? '';

      const intervalUnit =
        schedule.intervalUnitName ?? '';

      return intervalValue && intervalUnit
        ? `Every ${intervalValue} ${intervalUnit}`
        : 'Interval';
    }

    if (recurrenceType === 'Weekly') {
      return schedule.daysOfWeek
        ? `Weekly (${this.formatDaysOfWeek(
            schedule.daysOfWeek
          )})`
        : 'Weekly';
    }

    if (recurrenceType === 'Monthly') {
      return schedule.dayOfMonth
        ? `Monthly on day ${schedule.dayOfMonth}`
        : 'Monthly';
    }

    if (recurrenceType === 'Daily') {
      return schedule.timeOfDay
        ? `Daily at ${this.formatTime(
            schedule.timeOfDay
          )}`
        : 'Daily';
    }

    return recurrenceType;
  }

  executionDuration(
    row: IRecurringScheduleExecutionHistory
  ): string {
    if (!row.startedDateTime) {
      return '—';
    }

    const start =
      new Date(row.startedDateTime);

    const end =
      row.completedDateTime
        ? new Date(row.completedDateTime)
        : new Date();

    const milliseconds =
      end.getTime() - start.getTime();

    if (
      Number.isNaN(milliseconds) ||
      milliseconds < 0
    ) {
      return '—';
    }

    const totalSeconds =
      Math.floor(milliseconds / 1000);

    const hours =
      Math.floor(totalSeconds / 3600);

    const minutes =
      Math.floor(
        (totalSeconds % 3600) / 60
      );

    const seconds =
      totalSeconds % 60;

    if (hours > 0) {
      return `${hours}h ${minutes}m ${seconds}s`;
    }

    if (minutes > 0) {
      return `${minutes}m ${seconds}s`;
    }

    return `${seconds}s`;
  }

  statusClass(
    status: string | null | undefined
  ): string {
    const normalizedStatus =
      status?.trim().toLowerCase() ?? '';

    if (
      normalizedStatus === 'completed' ||
      normalizedStatus === 'passed' ||
      normalizedStatus === 'success'
    ) {
      return 'execution-status-success';
    }

    if (
      normalizedStatus === 'failed' ||
      normalizedStatus === 'error'
    ) {
      return 'execution-status-failed';
    }

    if (
      normalizedStatus === 'running' ||
      normalizedStatus === 'in progress' ||
      normalizedStatus === 'inprogress'
    ) {
      return 'execution-status-running';
    }

    if (
      normalizedStatus === 'pending' ||
      normalizedStatus === 'queued'
    ) {
      return 'execution-status-pending';
    }

    if (
      normalizedStatus === 'cancelled' ||
      normalizedStatus === 'canceled'
    ) {
      return 'execution-status-cancelled';
    }

    return 'execution-status-default';
  }

  statusIcon(
    status: string | null | undefined
  ): string {
    const normalizedStatus =
      status?.trim().toLowerCase() ?? '';

    if (
      normalizedStatus === 'completed' ||
      normalizedStatus === 'passed' ||
      normalizedStatus === 'success'
    ) {
      return 'fa-check-circle';
    }

    if (
      normalizedStatus === 'failed' ||
      normalizedStatus === 'error'
    ) {
      return 'fa-times-circle';
    }

    if (
      normalizedStatus === 'running' ||
      normalizedStatus === 'in progress' ||
      normalizedStatus === 'inprogress'
    ) {
      return 'fa-spinner fa-spin';
    }

    if (
      normalizedStatus === 'pending' ||
      normalizedStatus === 'queued'
    ) {
      return 'fa-clock';
    }

    if (
      normalizedStatus === 'cancelled' ||
      normalizedStatus === 'canceled'
    ) {
      return 'fa-ban';
    }

    return 'fa-info-circle';
  }

  private isCompletedStatus(
    status: string
  ): boolean {
    const value =
      status?.trim().toLowerCase();

    return (
      value === 'completed' ||
      value === 'passed' ||
      value === 'success'
    );
  }

  private isFailedStatus(
    status: string
  ): boolean {
    const value =
      status?.trim().toLowerCase();

    return (
      value === 'failed' ||
      value === 'error'
    );
  }

  private isInProgressStatus(
    status: string
  ): boolean {
    const value =
      status?.trim().toLowerCase();

    return (
      value === 'pending' ||
      value === 'queued' ||
      value === 'running' ||
      value === 'in progress' ||
      value === 'inprogress'
    );
  }

  private formatDaysOfWeek(
    daysOfWeek: string
  ): string {
    const dayNames: Record<number, string> = {
      0: 'Sun',
      1: 'Mon',
      2: 'Tue',
      3: 'Wed',
      4: 'Thu',
      5: 'Fri',
      6: 'Sat'
    };

    return daysOfWeek
      .split(',')
      .map(value => Number(value.trim()))
      .filter(value => dayNames[value])
      .map(value => dayNames[value])
      .join(', ');
  }

  private formatTime(
    value: string
  ): string {
    if (!value) {
      return '';
    }

    const parts =
      value.split(':');

    const hours =
      Number(parts[0]);

    const minutes =
      Number(parts[1] ?? 0);

    const suffix =
      hours >= 12
        ? 'PM'
        : 'AM';

    const displayHour =
      hours % 12 || 12;

    return `${displayHour}:${minutes
      .toString()
      .padStart(2, '0')} ${suffix}`;
  }

  viewExecution(
    row: IRecurringScheduleExecutionHistory
  ): void {
    this.router.navigate([
      '/execution-history',
      row.executionId
    ]);
  }

  back(): void {
    this.router.navigate([
      '/recurring-schedules'
    ]);
  }

  openHistoryHelp(): void {
    alert(
      'Recurring Schedule History shows executions generated by this schedule.'
    );
  }
}