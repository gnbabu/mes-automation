import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import {
  IAssignmentOption,
  ILoginUserModel,
  IRecurringScheduleRequest,
  INavigation
} from '@interfaces';

import {
  CommonToasterService,
  EnvironmentService,
  LoginUserService,
  RecurringScheduleService,
  NavigationService
} from '@services';

import {
  BreadcrumbComponent
} from 'app/core/components/breadcrumb/breadcrumb.component';

import {
  AppDropdownComponent
} from 'app/core/components/app-dropdown/app-dropdown.component';

import {
  AppMultiselectDropdownComponent
} from 'app/core/components/app-multiselect-dropdown/app-multiselect-dropdown.component';

@Component({
  standalone: true,
  selector: 'app-recurring-schedule-form',
  imports: [
    CommonModule,
    FormsModule,
    AppDropdownComponent,
    AppMultiselectDropdownComponent,
    BreadcrumbComponent
  ],
  templateUrl: './recurring-schedule-form.component.html',
  styleUrl: './recurring-schedule-form.component.css'
})
export class RecurringScheduleFormComponent implements OnInit {

  /*
   * The browser and execution mode options are strings.
   * The custom dropdown requires a text accessor because
   * string options do not contain a name property.
   */
  identityTextAccessor =
    (option: string): string => option;

  /*
   * Edit state
   */
  isEdit = false;
  scheduleId!: number;
  isSaving = false;
  permission?: INavigation;

  /*
   * Navigation state
   */
  returnToTestExecution = false;
  preselectedExecutionTypeId?: number;
  preselectedTargetIds: number[] = [];
  preselectedEnvironmentId?: number;

  /*
   * Execution type
   */
  selectedExecutionTypeId = 2;

  executionTypeOptions = [
    {
      id: 1,
      name: 'Release'
    },
    {
      id: 2,
      name: 'Test Suite'
    },
    {
      id: 3,
      name: 'Test Case'
    }
  ];

  executionTypeTextAccessor =
    (item: any): string => item?.name ?? '';

  /*
   * Targets
   */
  targetOptions: any[] = [];
  selectedTargets: any[] = [];
  selectedTargetNames: string[] = [];
  selectedTargetName = '';

  targetTextAccessor = (item: any): string => {

    if (!item) {
      return '';
    }

    const prefix =
      this.selectedExecutionTypeId === 1 ? 'RE' :
        this.selectedExecutionTypeId === 2 ? 'TS' :
          this.selectedExecutionTypeId === 3 ? 'TC' : '';

    const name =
      item.name ??
      item.testSuiteName ??
      item.releaseName ??
      item.testCaseName ??
      '';

    return `${prefix}-${item.id} - ${name}`;
  };

  /*
   * Environment
   */
  environments: any[] = [];
  selectedEnvironmentId: number | null = null;
  selectedEnvironmentName = '';

  environmentTextAccessor =
    (environment: any): string =>
      environment?.environmentName ?? '';

  /*
   * Login user
   */
  loginUsers: ILoginUserModel[] = [];

  /*
   * Schedule
   */
  recurrenceType = 'Daily';

  recurrenceTypeOptions = [
    'Daily',
    'Weekly',
    'Monthly',
    'Interval'
  ];

  dayOptions = [
    {
      value: 0,
      label: 'Sun'
    },
    {
      value: 1,
      label: 'Mon'
    },
    {
      value: 2,
      label: 'Tue'
    },
    {
      value: 3,
      label: 'Wed'
    },
    {
      value: 4,
      label: 'Thu'
    },
    {
      value: 5,
      label: 'Fri'
    },
    {
      value: 6,
      label: 'Sat'
    }
  ];

  selectedDays: number[] = [];
  dayOfMonth: number | null = null;
  timeOfDay = '22:00';
  endDate = '';

  intervalValue = 5;

  intervalUnitId: number | null = null;

  intervalUnitOptions: any[] = [];

  intervalUnitTextAccessor =
    (item: any): string =>
      item?.intervalUnitName ?? '';

  /*
   * Execution settings
   */
  browser = 'Chrome';

  browserOptions = [
    'Chrome',
    'Edge'
  ];

  executionMode = 'Scheduled';

  executionModeOptions = [
    'Scheduled'
  ];

  /*
   * Notifications
   */
  notifyOnFailure = true;
  notifyOnCompletion = false;
  notifyOnStart = false;

  /*
   * Notes
   */
  notes = '';

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private recurringScheduleService: RecurringScheduleService,
    private environmentService: EnvironmentService,
    private loginUserService: LoginUserService,
    private toaster: CommonToasterService,
    private navigationService: NavigationService
  ) {
  }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'RECURRING_SCHEDULES'
      );

    this.loadEnvironments();
    this.loadIntervalUnits();

    const navigationState =
      history.state ?? {};

    this.returnToTestExecution =
      navigationState.returnToTestExecution === true;

    this.preselectedExecutionTypeId =
      navigationState.executionTypeId;

    this.preselectedTargetIds =
      navigationState.preselectedTargetIds ?? [];

    this.preselectedEnvironmentId =
      navigationState.preselectedEnvironmentId;

    const idParam =
      this.route.snapshot.paramMap.get('id');

    this.isEdit = !!idParam;

    const hasPermission =
      this.isEdit
        ? this.permission?.canEdit
        : this.permission?.canCreate;

    if (!hasPermission) {

      this.toaster.error(
        'You do not have permission to access this page.'
      );

      this.router.navigate([
        '/recurring-schedules'
      ]);

      return;
    }

    if (
      !this.isEdit &&
      this.preselectedEnvironmentId
    ) {
      this.selectedEnvironmentId =
        this.preselectedEnvironmentId;

      this.setSelectedEnvironmentName();
    }

    if (idParam) {
      this.scheduleId = Number(idParam);

      if (
        !Number.isInteger(this.scheduleId) ||
        this.scheduleId <= 0
      ) {
        this.toaster.error(
          'The recurring schedule ID is invalid.'
        );

        this.router.navigate([
          '/recurring-schedules'
        ]);

        return;
      }

      this.loadSchedule();
      return;
    }

    if (this.preselectedExecutionTypeId) {
      this.selectedExecutionTypeId =
        this.preselectedExecutionTypeId;
    }

    this.loadTargets();
  }

  private loadIntervalUnits(): void {
    this.recurringScheduleService
      .getIntervalUnits()
      .subscribe({
        next: (units) => {
          this.intervalUnitOptions =
            units ?? [];

          /*
          * Default new Interval schedules to Minutes.
          */
          if (
            !this.isEdit &&
            !this.intervalUnitId
          ) {
            const minutes =
              this.intervalUnitOptions.find(
                unit =>
                  unit.intervalUnitName === 'Minutes'
              );

            this.intervalUnitId =
              minutes?.intervalUnitId ?? null;
          }
        },
        error: () => {
          this.intervalUnitOptions = [];

          this.toaster.error(
            'Failed to load interval units.'
          );
        }
      });
  }

  /*
   * Environment loading
   */

  get selectedIntervalUnitName(): string {
    const unit =
      this.intervalUnitOptions.find(
        item =>
          item.intervalUnitId ===
          this.intervalUnitId
      );

    return unit?.intervalUnitName ?? '';
  }

  private loadEnvironments(): void {
    this.environmentService
      .getAll()
      .subscribe({
        next: (environments) => {
          this.environments =
            environments ?? [];

          /*
           * If the schedule was loaded before the environment
           * collection, resolve its display name now.
           */
          this.setSelectedEnvironmentName();
        },
        error: () => {
          this.environments = [];

          this.toaster.error(
            'Failed to load environments.'
          );
        }
      });
  }

  onEnvironmentChange(
    environmentId: number
  ): void {
    this.selectedEnvironmentId =
      environmentId || null;

    this.setSelectedEnvironmentName();
  }

  private setSelectedEnvironmentName(): void {
    if (!this.selectedEnvironmentId) {
      this.selectedEnvironmentName = '';
      return;
    }

    const environment =
      this.environments.find(
        item =>
          item.environmentId ===
          this.selectedEnvironmentId
      );

    if (environment) {
      this.selectedEnvironmentName =
        environment.environmentName ?? '';
    }
  }

  get requiresLoginUser(): boolean {
    return this.loginUsers.length > 0;
  }

  loginUserLabel(
    loginUser: ILoginUserModel
  ): string {
    return `${loginUser.userRole} - ${loginUser.userName}`;
  }

  /*
   * Execution type and target loading
   */

  onExecutionTypeChange(
    executionTypeId?: number
  ): void {
    if (executionTypeId != null) {
      this.selectedExecutionTypeId =
        executionTypeId;
    }

    this.selectedTargets = [];
    this.selectedTargetNames = [];
    this.selectedTargetName = '';
    this.targetOptions = [];

    this.loadTargets();
  }

  private loadTargets(): void {
    if (!this.selectedExecutionTypeId) {
      return;
    }

    this.recurringScheduleService
      .getTargets(
        this.selectedExecutionTypeId
      )
      .subscribe({
        next: (targets) => {
          this.targetOptions =
            targets ?? [];

          if (
            this.preselectedTargetIds.length > 0
          ) {
            this.selectedTargets =
              this.targetOptions.filter(
                target =>
                  this.preselectedTargetIds.includes(
                    target.id
                  )
              );

            this.onTargetsChange(
              this.selectedTargets
            );

            /*
             * Prevent a later execution-type change from
             * selecting the previous target IDs.
             */
            this.preselectedTargetIds = [];
          }
        },
        error: () => {
          this.targetOptions = [];

          this.toaster.error(
            'Failed to load targets.'
          );
        }
      });
  }

  onTargetsChange(
    targets: IAssignmentOption[]
  ): void {
    this.selectedTargets =
      targets ?? [];

    this.selectedTargetNames =
      this.selectedTargets.map(
        target =>
          this.targetTextAccessor(target)
      );
  }

  /*
   * Weekly schedule
   */

  toggleDay(day: number): void {
    const index =
      this.selectedDays.indexOf(day);

    if (index >= 0) {
      this.selectedDays.splice(
        index,
        1
      );

      return;
    }

    this.selectedDays.push(day);

    this.selectedDays.sort(
      (first, second) =>
        first - second
    );
  }

  isDaySelected(
    day: number
  ): boolean {
    return this.selectedDays.includes(day);
  }

  /*
   * Summary values
   */

  get frequencySummary(): string {

    if (this.recurrenceType === 'Interval') {

      const intervalUnitName =
        this.selectedIntervalUnitName;

      if (
        !this.intervalValue ||
        !this.intervalUnitId ||
        !intervalUnitName
      ) {
        return 'Interval';
      }

      const unit =
        this.intervalValue === 1
          ? intervalUnitName.replace(/s$/, '')
          : intervalUnitName;

      return `Every ${this.intervalValue} ${unit.toLowerCase()}`;
    }

    if (this.recurrenceType === 'Weekly') {

      if (!this.selectedDays.length) {
        return 'Weekly';
      }

      const selectedDayLabels =
        this.selectedDays
          .map(
            selectedDay =>
              this.dayOptions.find(
                option =>
                  option.value === selectedDay
              )?.label
          )
          .filter(
            label =>
              !!label
          );

      return `Weekly (${selectedDayLabels.join(', ')})`;
    }

    if (this.recurrenceType === 'Monthly') {

      if (!this.dayOfMonth) {
        return 'Monthly';
      }

      return `Monthly on day ${this.dayOfMonth}`;
    }

    return 'Daily';
  }

  get targetSummary(): string {
    if (this.isEdit) {
      return this.selectedTargetName ||
        'Not Selected';
    }

    if (!this.selectedTargets.length) {
      return 'Not Selected';
    }

    if (this.selectedTargets.length === 1) {
      return this.selectedTargetNames[0] ||
        '1 selected';
    }

    return `${this.selectedTargets.length} selected`;
  }

  get selectedExecutionTypeName(): string {
    const executionType =
      this.executionTypeOptions.find(
        option =>
          option.id ===
          this.selectedExecutionTypeId
      );

    return executionType?.name ??
      'Not Selected';
  }

  /*
   * Validation
   */

  get isInvalid(): boolean {

    if (!this.selectedExecutionTypeId) {
      return true;
    }

    /*
    * Create mode uses selectedTargets.
    * Edit mode uses the locked target loaded from the API.
    */
    if (
      !this.isEdit &&
      this.selectedTargets.length === 0
    ) {
      return true;
    }

    if (
      this.isEdit &&
      !this.selectedTargetName
    ) {
      return true;
    }

    if (!this.selectedEnvironmentId) {
      return true;
    }

    if (!this.browser) {
      return true;
    }

    if (!this.recurrenceType) {
      return true;
    }

    if (!this.timeOfDay) {
      return true;
    }

    /*
    * Weekly validation
    */
    if (
      this.recurrenceType === 'Weekly' &&
      this.selectedDays.length === 0
    ) {
      return true;
    }

    /*
    * Monthly validation
    */
    if (
      this.recurrenceType === 'Monthly' &&
      (
        !this.dayOfMonth ||
        this.dayOfMonth < 1 ||
        this.dayOfMonth > 31
      )
    ) {
      return true;
    }

    /*
    * Interval validation
    */
    if (this.recurrenceType === 'Interval') {

      if (
        !this.intervalValue ||
        this.intervalValue < 1
      ) {
        return true;
      }

      if (!this.intervalUnitId) {
        return true;
      }

      const intervalUnitName =
        this.selectedIntervalUnitName;

      if (
        intervalUnitName === 'Minutes' &&
        this.intervalValue > 1440
      ) {
        return true;
      }

      if (
        intervalUnitName === 'Hours' &&
        this.intervalValue > 24
      ) {
        return true;
      }
    }

    return false;
  }

  /*
   * Save
   */

  save(): void {

    const hasPermission =
      this.isEdit
        ? this.permission?.canEdit
        : this.permission?.canCreate;

    if (!hasPermission) {
      return;
    }

    if (this.isSaving) {
      return;
    }

    if (this.isInvalid) {
      this.toaster.error(
        'Please fill in all required fields.'
      );

      return;
    }

    const targetIds =
      this.isEdit
        ? []
        : this.selectedTargets.map(
          target => target.id
        );

    const request: IRecurringScheduleRequest = {

      executionTypeId:
        this.selectedExecutionTypeId,

      targetIds,

      environmentId:
        this.selectedEnvironmentId!,

      recurrenceType:
        this.recurrenceType,

      /*
      * Weekly only
      */
      daysOfWeek:
        this.recurrenceType === 'Weekly'
          ? this.selectedDays.join(',')
          : undefined,

      /*
      * Monthly only
      */
      dayOfMonth:
        this.recurrenceType === 'Monthly'
          ? this.dayOfMonth!
          : undefined,

      /*
      * Interval only
      */
      intervalValue:
        this.recurrenceType === 'Interval'
          ? this.intervalValue
          : undefined,

      intervalUnitId:
        this.recurrenceType === 'Interval'
          ? this.intervalUnitId!
          : undefined,

      timeOfDay:
        this.timeOfDay,

      browser:
        this.browser,

      endDate:
        this.endDate || undefined,

      notes:
        this.notes.trim() || undefined,

      notifyOnFailure:
        this.notifyOnFailure,

      notifyOnCompletion:
        this.notifyOnCompletion,

      notifyOnStart:
        this.notifyOnStart
    };

    this.isSaving = true;

    if (this.isEdit) {
      this.updateSchedule(request);
      return;
    }

    this.createSchedule(request);
  }

  private createSchedule(
    request: IRecurringScheduleRequest
  ): void {
    this.recurringScheduleService
      .create(request)
      .subscribe({
        next: () => {
          this.toaster.success(
            'Recurring schedule created successfully.'
          );

          this.navigateAfterSave();
        },
        error: () => {
          this.isSaving = false;
        }
      });
  }

  private updateSchedule(
    request: IRecurringScheduleRequest
  ): void {
    this.recurringScheduleService
      .update(
        this.scheduleId,
        request
      )
      .subscribe({
        next: () => {
          this.toaster.success(
            'Recurring schedule updated successfully.'
          );

          this.router.navigate([
            '/recurring-schedules'
          ]);
        },
        error: () => {
          this.isSaving = false;
        }
      });
  }

  private navigateAfterSave(): void {
    if (this.returnToTestExecution) {
      this.router.navigate([
        '/test-case-execution-panel'
      ]);

      return;
    }

    this.router.navigate([
      '/recurring-schedules'
    ]);
  }

  /*
   * Edit loading
   */

  private loadSchedule(): void {
    this.recurringScheduleService
      .getById(this.scheduleId)
      .subscribe({
        next: (schedule) => {
          /*
           * Cast locally so the component can restore fields
           * while the shared schedule interface is updated
           * separately.
           */
          const loadedSchedule =
            schedule as any;

          this.selectedExecutionTypeId =
            loadedSchedule.executionTypeId;

          this.selectedTargetName =
            loadedSchedule.entityName ??
            loadedSchedule.targetName ??
            loadedSchedule.executionTargetName ??
            loadedSchedule.entityId?.toString() ??
            '';

          /*
           * Keep a local target representation so the form
           * consistently recognizes an existing target.
           */
          if (loadedSchedule.entityId) {
            this.selectedTargets = [
              {
                id: loadedSchedule.entityId,
                name: this.selectedTargetName
              }
            ];

            this.selectedTargetNames = [
              this.selectedTargetName
            ];
          }

          this.selectedEnvironmentId =
            loadedSchedule.environmentId ?? null;

          this.selectedEnvironmentName =
            loadedSchedule.environmentName ?? '';

          this.browser =
            loadedSchedule.browser ?? 'Chrome';

          this.recurrenceType =
            loadedSchedule.recurrenceType ??
            loadedSchedule.scheduleTypeName ??
            'Daily';

          this.selectedDays =
            this.parseSelectedDays(
              loadedSchedule.daysOfWeek
            );

          this.dayOfMonth =
            loadedSchedule.dayOfMonth ?? null;

          /*
          * Interval
          */
          this.intervalValue =
            loadedSchedule.intervalValue ?? 5;

          this.intervalUnitId =
            loadedSchedule.intervalUnitId ?? null;

          this.timeOfDay =
            this.normalizeTime(
              loadedSchedule.timeOfDay
            );

          this.endDate =
            this.normalizeDate(
              loadedSchedule.endDate
            );

          this.notes =
            loadedSchedule.notes ?? '';

          this.notifyOnFailure =
            loadedSchedule.notifyOnFailure ?? true;

          this.notifyOnCompletion =
            loadedSchedule.notifyOnCompletion ?? false;

          this.notifyOnStart =
            loadedSchedule.notifyOnStart ?? false;

          if (this.selectedEnvironmentId) {
            this.setSelectedEnvironmentName();
          }
        },
        error: () => {
          this.toaster.error(
            'Failed to load the recurring schedule.'
          );

          this.router.navigate([
            '/recurring-schedules'
          ]);
        }
      });
  }

  private parseSelectedDays(
    daysOfWeek: string | number[] | null | undefined
  ): number[] {
    if (
      Array.isArray(daysOfWeek)
    ) {
      return daysOfWeek
        .map(
          day =>
            Number(day)
        )
        .filter(
          day =>
            Number.isInteger(day) &&
            day >= 0 &&
            day <= 6
        )
        .sort(
          (first, second) =>
            first - second
        );
    }

    if (!daysOfWeek) {
      return [];
    }

    return daysOfWeek
      .split(',')
      .map(
        day =>
          Number(day.trim())
      )
      .filter(
        day =>
          Number.isInteger(day) &&
          day >= 0 &&
          day <= 6
      )
      .sort(
        (first, second) =>
          first - second
      );
  }

  private normalizeTime(
    value: string | null | undefined
  ): string {
    if (!value) {
      return '22:00';
    }

    /*
     * Supports values such as:
     * 22:00
     * 22:00:00
     */
    return value.substring(
      0,
      5
    );
  }

  private normalizeDate(
    value: string | null | undefined
  ): string {
    if (!value) {
      return '';
    }

    /*
     * HTML date inputs require yyyy-MM-dd.
     * This also handles ISO date/time values.
     */
    return value.substring(
      0,
      10
    );
  }

  /*
   * Navigation
   */

  cancel(): void {
    if (this.returnToTestExecution) {
      this.router.navigate([
        '/test-case-execution-panel'
      ]);

      return;
    }

    this.router.navigate([
      '/recurring-schedules'
    ]);
  }

  openEnvironmentHelp(): void {
    alert(
      'Recurring Schedule Help'
    );
  }
}