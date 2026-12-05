import { CommonModule } from '@angular/common';
import { Component, OnInit, TemplateRef, ViewChild } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { GridColumn, IRecurringSchedule, IDropdownOption, INavigation } from '@interfaces';
import { CommonToasterService, ConfirmService, RecurringScheduleService, NavigationService } from '@services';
import { DataGridComponent } from 'app/core/components/data-grid/data-grid.component';
import { pairBadgeTextColor } from 'app/core/utils/badge-class.util';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { FormsModule } from '@angular/forms';


type IRecurringScheduleRow = IRecurringSchedule;

@Component({
  standalone: true,
  selector: 'app-recurring-schedules',
  imports: [CommonModule, RouterModule, DataGridComponent, BreadcrumbComponent, AppDropdownComponent, FormsModule],
  templateUrl: './recurring-schedules.component.html',
  styleUrl: './recurring-schedules.component.css',
})
export class RecurringSchedulesComponent implements OnInit {
  @ViewChild('nextRunTemplate', { static: true }) nextRunTemplate!: TemplateRef<any>;
  @ViewChild('lastRunTemplate', { static: true }) lastRunTemplate!: TemplateRef<any>;
  @ViewChild('createdByTemplate', { static: true }) createdByTemplate!: TemplateRef<any>;
  @ViewChild('statusTemplate', { static: true }) statusTemplate!: TemplateRef<any>;
  @ViewChild('actionsTemplate', { static: true }) actionsTemplate!: TemplateRef<any>;

  columns: GridColumn[] = [];
  schedules: IRecurringScheduleRow[] = [];
  loading = false;
  permission?: INavigation;

  totalSchedules = 0;
  activeSchedules = 0;
  pausedSchedules = 0;
  completedSchedules = 0;

  currentTime = new Date();

  executionTypeOptions: IDropdownOption[] = [];

  releaseOptions: IDropdownOption[] = [];

  testSuiteOptions: IDropdownOption[] = [];

  environmentOptions: IDropdownOption[] = [];

  selectedExecutionTypeId?: number;

  selectedReleaseId?: number;

  selectedTestSuiteId?: number;

  selectedEnvironmentId?: number;

  selectedStatus?: number;

  statusOptions = [
    {
      id: 1,
      name: 'Active'
    },
    {
      id: 2,
      name: 'Paused'
    }
  ];


  private readonly dayOptions = [
    { value: 0, label: 'Sun' },
    { value: 1, label: 'Mon' },
    { value: 2, label: 'Tue' },
    { value: 3, label: 'Wed' },
    { value: 4, label: 'Thu' },
    { value: 5, label: 'Fri' },
    { value: 6, label: 'Sat' },
  ];

  constructor(
    private recurringScheduleService: RecurringScheduleService,
    private confirmService: ConfirmService,
    private toaster: CommonToasterService,
    private router: Router,
    private navigationService: NavigationService
  ) {}

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'RECURRING_SCHEDULES'
      );

    this.setupColumns();
    this.loadFilterOptions();
    this.load();
  }

  private setupColumns(): void {
    this.columns = [
      { field: 'executionTypeName', header: 'Execution Type', sortable: true },
      { field: 'entityId', header: 'Target Id', sortable: true },
      { field: 'environmentName', header: 'Environment', sortable: true },
      { field: 'recurrenceType', header: 'Schedule Type', sortable: true },
      { field: 'nextRunDateTime', header: 'Next Run', sortable: true, cellTemplate: this.nextRunTemplate },
      { field: 'lastRunDateTime', header: 'Last Run', sortable: true, cellTemplate: this.lastRunTemplate },
      { field: 'userName', header: 'Created By', sortable: true, cellTemplate: this.createdByTemplate },
      { field: 'isActive', header: 'Status', sortable: true, cellTemplate: this.statusTemplate },
      { field: 'executionScheduleId', header: 'Actions', sortable: false, cellTemplate: this.actionsTemplate },
    ];
  }

  private loadFilterOptions(): void {

    this.recurringScheduleService
      .getFilterOptions()
      .subscribe({
        next: (res) => {

          this.executionTypeOptions =
            res.executionTypes ?? [];

          this.releaseOptions =
            res.releaseOptions ?? [];

          this.testSuiteOptions =
            res.testSuiteOptions ?? [];

          this.environmentOptions =
            res.environmentOptions ?? [];
        }
      });
  }

  load(): void {
    this.loading = true;

    this.recurringScheduleService.getAll().subscribe({
      next: (res) => {

        console.log(res);

        this.schedules = res || [];

        this.totalSchedules =
          this.schedules.length;

        this.activeSchedules =
          this.schedules.filter(x => x.isActive)
            .length;

        this.pausedSchedules =
          this.schedules.filter(x => !x.isActive)
            .length;

        this.loading = false;
      },
      error: () => {
        this.loading = false;
      }
    });
  }


  pause(row: IRecurringScheduleRow): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.recurringScheduleService.pause(row.executionScheduleId).subscribe({
      next: () => {
        this.toaster.success('Schedule paused.');
        this.load();
      },
    });
  }

  resume(row: IRecurringScheduleRow): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.recurringScheduleService.resume(row.executionScheduleId).subscribe({
      next: () => {
        this.toaster.success('Schedule resumed.');
        this.load();
      },
    });
  }

  async delete(row: IRecurringScheduleRow): Promise<void> {

    if (!this.permission?.canDelete) {
      return;
    }  

    const confirmed = await this.confirmService.confirm(
      'Delete Execution Schedule',
      `Are you sure you want to permanently delete the ${row.executionTypeName} schedule for Target ID ${row.entityId}?`
    );

    if (!confirmed) {
      return;
    }

    this.recurringScheduleService.delete(
      row.executionScheduleId
    ).subscribe({
      next: () => {
        this.toaster.success('Execution schedule deleted.');
        this.load();
      }
    });
  }

  statusPillClass(isActive: boolean): string {
    return isActive ? pairBadgeTextColor('bg-success') : pairBadgeTextColor('bg-secondary');
  }

  viewHistory(row: IRecurringScheduleRow): void {

    if (!this.permission?.canView) {
      return;
    }

    this.router.navigate(['/recurring-schedules', row.executionScheduleId, 'history']);
  }

  edit(row: IRecurringScheduleRow): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.router.navigate(['/recurring-schedules', row.executionScheduleId, 'edit']);
  }

  openEnvironmentHelp(): void {
      // future wiki page, modal, PDF, etc.
      alert('Test Case Execution Summary');
  }
}
