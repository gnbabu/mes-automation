import { CommonModule } from '@angular/common';
import { Component, OnInit, TemplateRef, ViewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import {
  AppMultiselectDropdownComponent
} from 'app/core/components/app-multiselect-dropdown/app-multiselect-dropdown.component';
import {
  forkJoin,
  of,
  from,
  concatMap,
  toArray
} from 'rxjs';

import {
  catchError,
  map
} from 'rxjs/operators';
import {
  GridColumn,
  IAssignedTestCase,
  IAssignmentCreateUpdateRequest,
  IEnvironmentModel,
  IReleaseModel,
  ITestCaseModel,
  ITestSuiteModel,
  IUsers,
  INavigation
} from '@interfaces';
import {
  AuthService,
  CommonToasterService,
  TestCaseAssignmentService,
  NavigationService
} from '@services';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { DataGridComponent } from 'app/core/components/data-grid/data-grid.component';
import { pairBadgeTextColor } from 'app/core/utils/badge-class.util';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';


@Component({
  selector: 'app-test-case-assignment-user',
  standalone: true,
  imports: [AppDropdownComponent, CommonModule, FormsModule, DataGridComponent, BreadcrumbComponent, AppMultiselectDropdownComponent],
  templateUrl: './test-case-assignment-user.component.html',
  styleUrl: './test-case-assignment-user.component.css',
})
export class TestCaseAssignmentUserComponent implements OnInit {

  @ViewChild('assignmentActionsTemplate', { static: true })
  assignmentActionsTemplate!: TemplateRef<any>;

  @ViewChild('assignmentIdTemplate', { static: true })
  assignmentIdTemplate!: TemplateRef<any>;

  releases: IReleaseModel[] = [];
  selectedRelease: IReleaseModel | null = null;

  availableTestSuites: ITestSuiteModel[] = [];

  users: IUsers[] = [];
  selectedUserIds: string[] = [];
  permission?: INavigation;

  searchSuiteText = '';
  searchTestCaseText = '';

  environments: IEnvironmentModel[] = [];
  selectedEnvironment: IEnvironmentModel | null = null;

  selectedMethods: ITestCaseModel[] = [];

  selectedTestSuites: ITestSuiteModel[] = [];

  totalCases = 0;
  assignedCount = 0;
  unassignedCount = 0;

  assignmentSearchText = '';

  selectedAssignmentUserId: string | null = null;

  selectedAssignmentStatus: string | null = null;

  releaseTestCases: ITestCaseModel[] = [];

  availableTestCases: ITestCaseModel[] = [];

  currentAssignments: IAssignedTestCase[] = [];

  assignmentScope:
    'selected' | 'allInSuites' =
    'selected';

  assignmentBehavior:
    'replace' | 'add' =
    'add';

  statusOptions = [
    { statusName: 'All' },
    { statusName: 'Assigned' },
    { statusName: 'Unassigned' }
  ];

  isSavingAssignments = false;

  selectedStatusFilter: string | null = null;

  selectedAssignmentUser: {
    userId: string;
    userName: string;
  } | null = null;

  selectedAssignmentStatusOption: {
    statusName: string;
  } | null = null;

  assignmentUserOptions: {
    userId: string;
    userName: string;
  }[] = [];

  assignmentStatusOptions: {
    statusName: string;
  }[] = [];

  // Snapshot of the current tester's assignment set as of the last successful load
  // (tryLoadTestCases()'s Step 3 "myAssigned"), kept around purely so onSaveAssignments()
  // can diff the current selection against it to report real "N added, M removed" counts
  // instead of a generic "saved successfully" message.
  private originallyAssignedIds = new Set<number>();

  constructor(
    private authService: AuthService,
    private toaster: CommonToasterService,
    private testCaseAssignmentService: TestCaseAssignmentService,
    private router: Router,
    private route: ActivatedRoute,
    private navigationService: NavigationService
  ) { }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'TEST_CASE_ASSIGNMENT'
      );

    this.setupAssignmentColumns();
    this.restoreSelection();
    this.loadUsers();
  }

  clearAssignmentFilters(): void {

    this.assignmentSearchText = '';

    this.selectedAssignmentUser = null;
    this.selectedAssignmentUserId = null;

    this.selectedAssignmentStatusOption = null;
    this.selectedAssignmentStatus = null;
  }

  canUnassign(
    assignment: IAssignedTestCase
  ): boolean {

    return assignment.isActive === true;
  }

  get filteredCurrentAssignments(): IAssignedTestCase[] {

    const search =
      this.assignmentSearchText.trim().toLowerCase();

    return this.currentAssignments.filter(assignment => {

      const matchesSearch =
        !search ||
        String(assignment.testCaseAssignmentId ?? '')
          .includes(search) ||
        (assignment.testCaseName ?? '')
          .toLowerCase()
          .includes(search) ||
        (assignment.assignedUserName ?? '')
          .toLowerCase()
          .includes(search);

      const matchesUser =
        !this.selectedAssignmentUserId ||
        assignment.assignedUserId ===
        this.selectedAssignmentUserId;

      const matchesStatus =
        !this.selectedAssignmentStatus ||
        assignment.assignmentStatusName ===
        this.selectedAssignmentStatus;

      return matchesSearch &&
        matchesUser &&
        matchesStatus;
    });
  }

  canReassign(
    assignment: IAssignedTestCase
  ): boolean {

    return assignment.isActive === false;
  }

  viewAssignmentHistory(): void {

    if (!this.permission?.canView) {
      return;
    }

    if (
      !this.selectedEnvironment ||
      !this.selectedRelease
    ) {
      this.toaster.error(
        'Please select an Environment and Release.'
      );

      return;
    }

    this.router.navigate(
      ['/test-case-assignment-user-history'],
      {
        queryParams: {
          environmentId:
            this.selectedEnvironment.environmentId,

          releaseId:
            this.selectedRelease.releaseId,

          environmentName:
            this.selectedEnvironment.environmentName,

          releaseName:
            this.selectedRelease.releaseName
        }
      }
    );
  }

  loadEnvironments(): void {

    this.testCaseAssignmentService
      .getEnvironments()
      .subscribe({
        next: response => {

          this.environments =
            response || [];
        },

        error: () => {

          this.environments = [];

          this.toaster.error(
            'Unable to load environments.'
          );
        }
      });
  }

  private resetCounts(): void {

    this.totalCases = 0;

    this.assignedCount = 0;

    this.unassignedCount = 0;
  }

  userDisplayName = (user: IUsers): string => {
    const firstName = user.firstName?.trim() ?? '';
    const lastName = user.lastName?.trim() ?? '';
    const userName = user.userName?.trim() ?? '';

    const fullName = `${firstName} ${lastName}`.trim();

    return fullName
      ? `${fullName} (${userName})`
      : userName;
  };

  onEnvironmentChange(
    environment: IEnvironmentModel | null
  ): void {

    this.selectedEnvironment =
      environment;

    this.selectedRelease = null;

    this.selectedUserIds = [];

    this.releases = [];

    this.availableTestSuites = [];

    this.selectedTestSuites = [];

    this.availableTestCases = [];

    this.selectedMethods = [];

    this.currentAssignments = [];

    this.clearAssignmentFilters();

    this.resetCounts();

    if (!environment) {
      return;
    }

    this.loadReleasesByEnvironment(
      environment.environmentId
    );
  }


  loadReleasesByEnvironment(
    environmentId: number
  ): void {

    this.testCaseAssignmentService
      .getReleasesByEnvironment(
        environmentId
      )
      .subscribe({
        next: response => {

          this.releases =
            response || [];
        },

        error: () => {

          this.releases = [];

          this.toaster.error(
            'Unable to load releases.'
          );
        }
      });
  }

  get selectedTestSuiteCount(): number {
    return this.selectedTestSuites.length;
  }

  toggleTestCase(
    testCase: ITestCaseModel
  ): void {

    if (!this.permission?.canCreate) {
      return;
    }

    if (
      this.isTestCaseSelected(
        testCase.testCaseId
      )
    ) {

      this.selectedMethods =
        this.selectedMethods.filter(
          item =>
            item.testCaseId !==
            testCase.testCaseId
        );

    } else {

      this.selectedMethods = [
        ...this.selectedMethods,
        testCase
      ];
    }

    this.updateCounts();
  }

  selectAllTestCases(): void {

    if (!this.permission?.canCreate) {
      return;
    }

    const selectableTestCases =
      this.selectableVisibleTestCases;

    if (selectableTestCases.length === 0) {
      return;
    }

    if (this.areAllTestCasesSelected) {

      const selectableIds =
        new Set(
          selectableTestCases.map(
            testCase =>
              testCase.testCaseId
          )
        );

      this.selectedMethods =
        this.selectedMethods.filter(
          testCase =>
            !selectableIds.has(
              testCase.testCaseId
            )
        );

    } else {

      const selectedMap =
        new Map<number, ITestCaseModel>();

      this.selectedMethods.forEach(
        testCase =>
          selectedMap.set(
            testCase.testCaseId,
            testCase
          )
      );

      selectableTestCases.forEach(
        testCase =>
          selectedMap.set(
            testCase.testCaseId,
            testCase
          )
      );

      this.selectedMethods =
        Array.from(
          selectedMap.values()
        );
    }

    this.updateCounts();
  }

  private updateCounts(): void {

    this.totalCases =
      this.releaseTestCases.length;

    this.assignedCount =
      this.releaseTestCases.filter(
        testCase =>
          !!testCase.assignedUserName
      ).length;

    this.unassignedCount =
      this.totalCases -
      this.assignedCount;
  }

  get totalSelectedTestCases(): number {

    return this.availableTestCases.length;
  }

  clearSelectedTestCases(): void {

    this.selectedMethods = [];

    this.updateCounts();
  }

  get selectedTestCaseCount(): number {
    return this.selectedMethods.length;
  }

  get assignmentPercent(): number {

    if (this.totalCases === 0) {
      return 0;
    }

    return Math.round(
      (this.assignedCount / this.totalCases) * 100
    );
  }

  private setupAssignmentColumns(): void {

    this.assignmentColumns = [
      {
        field: 'testCaseAssignmentId',
        header: 'Assignment ID',
        sortable: true,
        cellTemplate: this.assignmentIdTemplate
      },
      {
        field: 'testCaseName',
        header: 'Test Case Name',
        sortable: true
      },
      {
        field: 'assignedUserName',
        header: 'Assigned User',
        sortable: true
      },
      {
        field: 'assignmentStatusName',
        header: 'Status',
        sortable: true
      },
      {
        field: 'testCaseAssignmentId',
        header: 'Actions',
        width: '230px',
        sortable: false,
        cellTemplate: this.assignmentActionsTemplate
      }
    ];
  }

  viewAssignmentRecordHistory(
    assignment: IAssignedTestCase
  ): void {

    if (!this.permission?.canView) {
      return;
    }

    if (
      !this.selectedEnvironment ||
      !this.selectedRelease
    ) {

      this.toaster.error(
        'Environment and Release information is missing.'
      );

      return;
    }

    if (!assignment.testCaseAssignmentId) {

      this.toaster.error(
        'Test Case Assignment ID is missing.'
      );

      return;
    }

    this.router.navigate(
      [
        '/test-case-assignment-user-history'
      ],
      {
        queryParams: {

          environmentId:
            this.selectedEnvironment.environmentId,

          releaseId:
            this.selectedRelease.releaseId,

          environmentName:
            this.selectedEnvironment.environmentName,

          releaseName:
            this.selectedRelease.releaseName,

          testCaseAssignmentId:
            assignment.testCaseAssignmentId,

          testCaseId:
            assignment.testCaseId,

          testCaseName:
            assignment.testCaseName
        }
      }
    );
  }



  get unassignedPercent(): number {

    if (this.totalCases === 0) {
      return 0;
    }

    return 100 - this.assignmentPercent;
  }

  assignmentColumns: GridColumn[] = [];

  get visibleTestSuites():
    ITestSuiteModel[] {

    const search =
      this.searchSuiteText
        .trim()
        .toLowerCase();

    if (!search) {
      return this.availableTestSuites;
    }

    return this.availableTestSuites.filter(
      suite =>
        suite.testSuiteName
          ?.toLowerCase()
          .includes(search) ||
        suite.version
          ?.toLowerCase()
          .includes(search)
    );
  }

  get visibleTestCases():
    ITestCaseModel[] {

    const search =
      this.searchTestCaseText
        .trim()
        .toLowerCase();

    return this.availableTestCases.filter(
      testCase => {

        const matchesSearch =
          !search ||
          testCase.testCaseName
            ?.toLowerCase()
            .includes(search) ||
          testCase.testCaseDescription
            ?.toLowerCase()
            .includes(search);

        const matchesStatus =
          !this.selectedStatusFilter ||
          this.selectedStatusFilter ===
          'All' ||
          (
            this.selectedStatusFilter ===
            'Assigned' &&
            !!testCase.assignedUserName
          ) ||
          (
            this.selectedStatusFilter ===
            'Unassigned' &&
            !testCase.assignedUserName
          );

        return matchesSearch &&
          matchesStatus;
      }
    );
  }

  unassign(
    assignment: IAssignedTestCase
  ): void {

    if (!this.permission?.canEdit) {
      return;
    }

    const testCaseAssignmentId =
      assignment.testCaseAssignmentId;

    if (!testCaseAssignmentId) {

      this.toaster.error(
        'Test Case Assignment ID is missing.'
      );

      return;
    }

    const confirmed =
      window.confirm(
        `Unassign "${assignment.testCaseName}" from ` +
        `"${assignment.assignedUserName}"?`
      );

    if (!confirmed) {
      return;
    }

    const modifiedBy =
      this.authService
        .getLoggedInUserId();

    if (!modifiedBy) {

      this.toaster.error(
        'Logged-in user information is missing.'
      );

      return;
    }

    this.testCaseAssignmentService
      .unassignTestCase(
        testCaseAssignmentId,
        modifiedBy
      )
      .subscribe({
        next: response => {

          this.toaster.success(
            response?.message ||
            'Test Case unassigned successfully.'
          );

          this.selectedMethods =
            this.selectedMethods.filter(
              testCase =>
                testCase.testCaseId !==
                assignment.testCaseId
            );

          this.loadCurrentAssignments();
        },

        error: error => {

          console.error(
            'Unassign failed:',
            error
          );

          const message =
            typeof error?.error === 'string'
              ? error.error
              : error?.error?.message;

          this.toaster.error(
            message ||
            'Unable to unassign the Test Case.'
          );
        }
      });
  }

  reassign(
    assignment: IAssignedTestCase
  ): void {

    if (!this.permission?.canEdit) {
      return;
    }

    const testCase =
      this.releaseTestCases.find(
        testCase =>
          testCase.testCaseId ===
          assignment.testCaseId
      );

    if (!testCase) {

      this.toaster.error(
        'Test Case could not be found.'
      );

      return;
    }

    const suite =
      this.availableTestSuites.find(
        testSuite =>
          testSuite.testSuiteId ===
          testCase.testSuiteId
      );

    if (
      suite &&
      !this.isTestSuiteSelected(
        suite.testSuiteId
      )
    ) {

      this.selectedTestSuites = [
        ...this.selectedTestSuites,
        suite
      ];
    }

    this.loadTestCasesForSelectedSuites();

    this.selectedMethods = [
      testCase
    ];

    this.assignmentScope =
      'selected';

    this.assignmentBehavior =
      'add';

    setTimeout(() => {

      document
        .getElementById(
          'assign-user-panel'
        )
        ?.scrollIntoView({
          behavior: 'smooth',
          block: 'center'
        });

    });
  }



  private restoreSelection(): void {

    const environmentId =
      Number(
        this.route.snapshot.queryParamMap.get(
          'environmentId'
        )
      );

    const releaseId =
      Number(
        this.route.snapshot.queryParamMap.get(
          'releaseId'
        )
      );

    this.testCaseAssignmentService
      .getEnvironments()
      .subscribe({
        next: response => {

          this.environments =
            response || [];

          if (
            !environmentId ||
            environmentId <= 0
          ) {
            return;
          }

          this.selectedEnvironment =
            this.environments.find(
              environment =>
                environment.environmentId ===
                environmentId
            ) || null;

          if (!this.selectedEnvironment) {
            return;
          }

          this.restoreRelease(
            environmentId,
            releaseId
          );
        },

        error: () => {

          this.environments = [];

          this.toaster.error(
            'Unable to load environments.'
          );
        }
      });
  }


  private restoreRelease(
    environmentId: number,
    releaseId: number
  ): void {

    this.testCaseAssignmentService
      .getReleasesByEnvironment(
        environmentId
      )
      .subscribe({
        next: response => {

          this.releases =
            response || [];

          if (
            !releaseId ||
            releaseId <= 0
          ) {
            return;
          }

          this.selectedRelease =
            this.releases.find(
              release =>
                release.releaseId ===
                releaseId
            ) || null;

          if (!this.selectedRelease) {
            return;
          }

          this.loadTestSuites(
            this.selectedRelease.releaseId
          );

          this.loadCurrentAssignments();
        },

        error: () => {

          this.releases = [];

          this.selectedRelease = null;

          this.toaster.error(
            'Unable to load releases.'
          );
        }
      });
  }

  onReleaseChange(
    release: IReleaseModel | null
  ): void {

    this.selectedRelease =
      release;

    this.selectedUserIds = [];

    this.availableTestSuites = [];

    this.selectedTestSuites = [];

    this.availableTestCases = [];

    this.selectedMethods = [];

    this.currentAssignments = [];

    this.clearAssignmentFilters();

    this.resetCounts();

    if (
      !release ||
      !release.releaseId
    ) {
      return;
    }

    this.router.navigate(
      [],
      {
        relativeTo:
          this.route,

        queryParams: {
          environmentId:
            this.selectedEnvironment
              ?.environmentId,

          releaseId:
            release.releaseId
        },

        queryParamsHandling:
          'merge',

        replaceUrl:
          true
      }
    );

    this.loadTestSuites(
      release.releaseId
    );

    this.loadCurrentAssignments();
  }

  get selectedUserName(): string {

    if (this.selectedUserIds.length === 0) {
      return 'None Selected';
    }

    const selectedUsers =
      this.users.filter(user =>
        this.selectedUserIds.includes(user.userId)
      );

    return selectedUsers
      .map(user => this.userDisplayName(user))
      .join(', ');
  }

  get selectedReleaseDisplay(): string {

    if (!this.selectedRelease) {
      return 'No Release Selected';
    }

    return `${this.selectedRelease.releaseName}
            v${this.selectedRelease.version}`;
  }

  get selectionSummary(): string {

    if (
      this.selectedMethods.length === 0
    ) {
      return 'No Test Cases Selected';
    }

    return `${this.selectedMethods.length}
            Test Case(s) Selected`;
  }

  getStatusBadgeClass(status?: string): string {

    switch (status) {

      case 'Passed':
        return 'bg-success';

      case 'Failed':
        return 'bg-danger';

      case 'InProgress':
        return 'bg-warning text-dark';

      case 'Queued':
      case 'Scheduled':
        return 'bg-info text-dark';

      case 'Cancelled':
        return 'bg-dark';

      case 'Skipped':
        return 'bg-secondary';

      case 'Inconclusive':
        return 'bg-warning text-dark';

      default:
        return 'bg-success';
    }
  }

  // Same convention as test-case-execution-panel.component.ts's releaseLifecycleBadgeClass/
  // release-management.component.ts's statusPillClass, so this badge matches the color
  // used everywhere else in the app.
  releaseLifecycleBadgeClass(lifecycle?: string): string {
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

  // Anything past 'Assigned' means it's entered the execution pipeline at all (not just
  // finished) - Queued/Scheduled/InProgress/Passed/Failed/Cancelled all lock it. Mirrors
  // the DB-side enforcement in usp_CreateOrUpdateAssignmentWithTestCases (the actual
  // source of truth); this is purely so the UI shows *why* a row can't be touched instead
  // of letting the user interact with something the server will silently ignore.
  private static readonly LOCKED_STATUSES = new Set([
    'Queued',
    'Scheduled',
    'InProgress',
    'Passed',
    'Failed',
    'Cancelled',
    // NUnit's own outcomes ([Ignore]/[Explicit] -> Skipped; unresolved assertion ->
    // Inconclusive), now that the runner reports these honestly - see.
    'Skipped',
    'Inconclusive',
  ]);

  private isLocked(status?: string): boolean {
    return (
      !!status && TestCaseAssignmentUserComponent.LOCKED_STATUSES.has(status)
    );
  }

  // Arrow function (not a regular method) so `this` stays bound to the component
  // instance even when DataGridComponent invokes it directly as a plain callback (via
  // [rowSelectableFn]) without preserving the calling context - same convention as
  // test-case-execution-panel.component.ts's isTestCaseSelectable. Safe to key off
  // row.testCaseStatus directly (no wrong-tester ambiguity) since Step 4's filter means a
  // visible row is only ever unassigned or assigned to the currently selected tester.
  isTestCaseSelectable = (row: ITestCaseModel): boolean => {
    return !this.isLocked(row.testCaseStatus);
  };

  private applyReleaseAssignmentState(): void {

    const activeAssignments =
      this.currentAssignments.filter(
        assignment => assignment.isActive
      );

    const assignedTestCaseIds =
      new Set(
        activeAssignments.map(
          assignment => assignment.testCaseId
        )
      );

    this.releaseTestCases =
      this.releaseTestCases.map(testCase => {

        const assignment =
          activeAssignments.find(
            item =>
              item.testCaseId === testCase.testCaseId
          );

        return {
          ...testCase,

          assignedUserName:
            assignment?.assignedUserName ?? ''
        };
      });

    this.totalCases =
      this.releaseTestCases.length;

    this.assignedCount =
      this.releaseTestCases.filter(
        testCase =>
          assignedTestCaseIds.has(testCase.testCaseId)
      ).length;

    this.unassignedCount =
      this.totalCases - this.assignedCount;
  }


  private loadReleaseTestCases(): void {

    if (
      this.availableTestSuites.length === 0
    ) {

      this.releaseTestCases = [];

      this.updateCounts();

      return;
    }

    const releaseId = this.selectedRelease?.releaseId;

    if (!releaseId) {
      this.releaseTestCases = [];
      this.updateCounts();
      return;
    }

    const requests =
      this.availableTestSuites.map(
        suite =>
          this.testCaseAssignmentService
            .getReleaseTestCasesByTestSuite(
              releaseId,
              suite.testSuiteId
            )
      );

    forkJoin(requests)
      .subscribe({
        next: responses => {

          const testCaseMap =
            new Map<
              number,
              ITestCaseModel
            >();

          responses
            .flat()
            .forEach(
              testCase => {

                testCaseMap.set(
                  testCase.testCaseId,
                  testCase
                );

              }
            );

          this.releaseTestCases =
            Array.from(
              testCaseMap.values()
            );

          this.applyReleaseAssignmentState();
        },

        error: () => {

          this.releaseTestCases = [];

          this.resetCounts();

          this.toaster.error(
            'Unable to load Test Cases for the selected Release.'
          );
        }
      });
  }

  loadTestSuites(
    releaseId: number
  ): void {

    this.testCaseAssignmentService
      .getTestSuitesByRelease(
        releaseId
      )
      .subscribe({
        next: response => {

          this.availableTestSuites =
            response || [];

          this.loadReleaseTestCases();

        },

        error: () => {

          this.availableTestSuites = [];

          this.availableTestCases = [];

          this.resetCounts();

          this.toaster.error(
            'Unable to load Test Suites.'
          );
        }
      });
  }

  loadUsers(): void {

    this.testCaseAssignmentService
      .getUsers()
      .subscribe({

        next: response => {

          this.users = response || [];

          this.buildAssignmentFilterOptions();
        },

        error: () => {

          this.users = [];

          this.buildAssignmentFilterOptions();

          this.toaster.error(
            'Unable to load users.'
          );
        }

      });
  }

  onSaveAssignments(): void {

    if (!this.permission?.canCreate) {
      return;
    }

    if (
      !this.selectedRelease ||
      this.selectedUserIds.length === 0
    ) {
      this.toaster.error(
        'Please select Release and at least one User.'
      );
      return;
    }

    const testCasesToAssign =
      this.assignmentScope === 'allInSuites'
        ? this.availableTestCases
        : this.selectedMethods;

    if (testCasesToAssign.length === 0) {
      this.toaster.error(
        'No Test Cases selected.'
      );
      return;
    }

    const assignedBy =
      this.authService.getLoggedInUserId();

    if (!assignedBy) {
      this.toaster.error(
        'Logged-in user information is missing.'
      );
      return;
    }

    const userIds = [
      ...new Set(this.selectedUserIds)
    ];

    const requests = userIds.map(userId => {

      const request: IAssignmentCreateUpdateRequest = {

        assignedUser: userId,

        assignedBy: assignedBy,

        assignmentStatus: 'Assigned',

        assignmentBehavior: this.assignmentBehavior,

        releaseId: this.selectedRelease!.releaseId,

        releaseName: this.selectedRelease!.releaseName,

        environment:
          this.selectedRelease!.environmentName,

        testCases: testCasesToAssign.map(testCase => ({
          testCaseId: testCase.testCaseId,
          testCaseDescription:
            testCase.testCaseDescription,
          testCaseStatus: 'Assigned'
        }))
      };

      return this.testCaseAssignmentService
        .saveAssignment(request)
        .pipe(
          map(response => ({
            userId,
            success: true,
            response
          })),
          catchError(error => {
            console.error(
              `Assignment failed for UserId ${userId}`,
              error
            );

            return of({
              userId,
              success: false,
              response: null
            });
          })
        );
    });

    this.isSavingAssignments = true;

    from(requests)
      .pipe(
        concatMap(request => request),
        toArray()
      )
      .subscribe({

        next: results => {

          this.isSavingAssignments = false;

          const successful =
            results.filter(x => x.success);

          const failed =
            results.filter(x => !x.success);

          const lockedCount =
            successful.reduce(
              (total, result) =>
                total +
                (result.response?.lockedCount ?? 0),
              0
            );

          if (successful.length > 0) {
            this.toaster.success(
              `Assignments processed for ${successful.length} user(s).`
            );
          }

          if (lockedCount > 0) {
            this.toaster.info(
              `${lockedCount} assignment operation(s) were blocked by execution locks.`
            );
          }

          if (failed.length > 0) {
            this.toaster.error(
              `Assignments failed for ${failed.length} user(s).`
            );
          }

          this.loadCurrentAssignments();
        },

        error: error => {

          this.isSavingAssignments = false;

          console.error(
            'Failed to save assignments:',
            error
          );

          this.toaster.error(
            'Failed to save assignments.'
          );
        }
      });
  }

  private showSaveResultToast(
    res: any,
    defaultMessage: string,
    addedCount = 0,
    removedCount = 0,
  ): void {
    const lockedCount = res?.lockedCount ?? 0;
    if (lockedCount > 0) {
      this.toaster.info(
        `${lockedCount} test case(s) could not be changed because they have already been executed.`,
      );
    } else if (addedCount > 0 || removedCount > 0) {
      const parts: string[] = [];
      if (addedCount > 0) parts.push(`${addedCount} added`);
      if (removedCount > 0) parts.push(`${removedCount} removed`);
      this.toaster.success(`Assignments saved: ${parts.join(', ')}.`);
    } else {
      this.toaster.success(defaultMessage);
    }
  }

  private applyAssignmentState(): void {

    const assignmentMap =
      new Map(
        this.currentAssignments.map(
          assignment => [
            assignment.testCaseId,
            assignment
          ]
        )
      );

    this.availableTestCases =
      this.availableTestCases.map(
        testCase => {

          const assignment =
            assignmentMap.get(
              testCase.testCaseId
            );

          return {
            ...testCase,

            assignedUserName:
              assignment
                ?.assignedUserName ??
              ''
          };
        }
      );

  }



  loadCurrentAssignments(): void {

    if (!this.selectedRelease) {
      return;
    }

    this.testCaseAssignmentService
      .getAssignmentsByRelease(
        this.selectedRelease.releaseId,
        true
      )
      .subscribe({

        next: response => {

          this.currentAssignments =
            response || [];

          this.originallyAssignedIds =
            new Set(
              this.currentAssignments
                .filter(assignment => assignment.isActive)
                .map(assignment => assignment.testCaseId)
            );

          this.buildAssignmentFilterOptions();

          this.applyReleaseAssignmentState();

          this.applyAssignmentState();
        },

        error: () => {

          this.currentAssignments = [];

          this.originallyAssignedIds.clear();

          this.buildAssignmentFilterOptions();

          this.applyReleaseAssignmentState();

          this.applyAssignmentState();

          this.toaster.error(
            'Unable to load current assignments.'
          );
        }

      });
  }

  onResetAssignments(): void {

    if (!this.permission?.canEdit) {
      return;
    }

    if (
      !this.selectedRelease ||
      this.selectedUserIds.length === 0
    ) {
      this.toaster.error(
        'Please select Release and at least one User.'
      );
      return;
    }

    const assignedBy =
      this.authService.getLoggedInUserId();

    if (!assignedBy) {
      this.toaster.error(
        'Logged-in user information is missing.'
      );
      return;
    }

    const requests =
      [...new Set(this.selectedUserIds)].map(userId => {

        const request: IAssignmentCreateUpdateRequest = {

          assignedUser: userId,

          assignedBy: assignedBy,

          assignmentStatus: 'Removed',

          assignmentBehavior: 'replace',

          releaseName:
            this.selectedRelease!.releaseName,

          environment:
            this.selectedRelease!.environmentName,

          releaseId:
            this.selectedRelease!.releaseId,

          testCases: []
        };

        return this.testCaseAssignmentService
          .saveAssignment(request)
          .pipe(
            map(response => ({
              userId,
              success: true,
              response
            })),
            catchError(error => {
              console.error(
                `Reset failed for UserId ${userId}`,
                error
              );

              return of({
                userId,
                success: false,
                response: null
              });
            })
          );
      });

    this.isSavingAssignments = true;

    from(requests)
      .pipe(
        concatMap(request => request),
        toArray()
      )
      .subscribe({

        next: results => {

          this.isSavingAssignments = false;

          const successful =
            results.filter(x => x.success);

          const failed =
            results.filter(x => !x.success);

          if (successful.length > 0) {
            this.toaster.success(
              `Assignments reset for ${successful.length} user(s).`
            );
          }

          if (failed.length > 0) {
            this.toaster.error(
              `Reset failed for ${failed.length} user(s).`
            );
          }

          this.selectedMethods = [];

          this.loadCurrentAssignments();
        },

        error: error => {

          this.isSavingAssignments = false;

          console.error(
            'Reset assignments failed:',
            error
          );

          this.toaster.error(
            'Failed to reset assignments.'
          );
        }
      });
  }

  isTestCaseSelected(
    testCaseId: number
  ): boolean {

    return this.selectedMethods.some(
      testCase =>
        testCase.testCaseId ===
        testCaseId
    );
  }

  get selectableVisibleTestCases():
    ITestCaseModel[] {

    return this.visibleTestCases.filter(
      testCase =>
        this.isTestCaseSelectable(
          testCase
        )
    );
  }

  isTestSuiteSelected(
    testSuiteId: number
  ): boolean {

    return this.selectedTestSuites.some(
      x => x.testSuiteId === testSuiteId
    );
  }

  toggleTestSuite(
    suite: ITestSuiteModel
  ): void {

    if (!this.permission?.canCreate) {
      return;
    }

    if (
      this.isTestSuiteSelected(
        suite.testSuiteId
      )
    ) {

      this.selectedTestSuites =
        this.selectedTestSuites.filter(
          item =>
            item.testSuiteId !==
            suite.testSuiteId
        );

    } else {

      this.selectedTestSuites = [
        ...this.selectedTestSuites,
        suite
      ];
    }

    this.loadTestCasesForSelectedSuites();
  }

  loadTestCasesForSelectedSuites(): void {

    if (
      this.selectedTestSuites.length === 0
    ) {

      this.availableTestCases = [];

      this.selectedMethods = [];

      return;
    }

    const releaseId = this.selectedRelease?.releaseId;

    if (!releaseId) {
      this.availableTestCases = [];
      this.selectedMethods = [];
      return;
    }

    const requests =
      this.selectedTestSuites.map(
        suite =>
          this.testCaseAssignmentService
            .getReleaseTestCasesByTestSuite(
              releaseId,
              suite.testSuiteId
            )
      );

    forkJoin(requests)
      .subscribe({
        next: responses => {

          const testCaseMap =
            new Map<
              number,
              ITestCaseModel
            >();

          responses
            .flat()
            .forEach(
              testCase =>
                testCaseMap.set(
                  testCase.testCaseId,
                  testCase
                )
            );

          this.availableTestCases =
            Array.from(
              testCaseMap.values()
            );

          const availableIds =
            new Set(
              this.availableTestCases.map(
                testCase =>
                  testCase.testCaseId
              )
            );

          this.selectedMethods =
            this.selectedMethods.filter(
              testCase =>
                availableIds.has(
                  testCase.testCaseId
                )
            );

          this.applyAssignmentState();
        },

        error: () => {

          this.availableTestCases = [];

          this.selectedMethods = [];

          this.toaster.error(
            'Unable to load Test Cases.'
          );
        }
      });
  }

  get areAllTestSuitesSelected():
    boolean {

    return (
      this.visibleTestSuites.length > 0 &&
      this.visibleTestSuites.every(
        suite =>
          this.isTestSuiteSelected(
            suite.testSuiteId
          )
      )
    );
  }


  selectAllTestSuites(): void {

    if (!this.permission?.canCreate) {
      return;
    }

    if (
      this.areAllTestSuitesSelected
    ) {

      const visibleSuiteIds =
        new Set(
          this.visibleTestSuites.map(
            suite =>
              suite.testSuiteId
          )
        );

      this.selectedTestSuites =
        this.selectedTestSuites.filter(
          suite =>
            !visibleSuiteIds.has(
              suite.testSuiteId
            )
        );

    } else {

      const selectedSuiteMap =
        new Map<
          number,
          ITestSuiteModel
        >();

      this.selectedTestSuites.forEach(
        suite =>
          selectedSuiteMap.set(
            suite.testSuiteId,
            suite
          )
      );

      this.visibleTestSuites.forEach(
        suite =>
          selectedSuiteMap.set(
            suite.testSuiteId,
            suite
          )
      );

      this.selectedTestSuites =
        Array.from(
          selectedSuiteMap.values()
        );
    }

    this.loadTestCasesForSelectedSuites();
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Test Case Execution Panel');
  }

  onAssignmentStatusChange(
    status: { statusName: string } | null
  ): void {

    this.selectedAssignmentStatusOption = status;

    this.selectedAssignmentStatus =
      status?.statusName ?? null;
  }

  getStatusClass(
    status?: string
  ): string {

    switch ((status || '').toLowerCase()) {

      case 'active':
        return 'bg-success';

      case 'completed':
        return 'bg-primary';

      case 'draft':
        return 'bg-secondary';

      case 'rejected':
        return 'bg-danger';

      default:
        return 'bg-info';
    }
  }

  onAssignmentUserChange(
    user: { userId: string; userName: string } | null
  ): void {

    this.selectedAssignmentUser = user;

    this.selectedAssignmentUserId =
      user?.userId ?? null;
  }

  private buildAssignmentFilterOptions(): void {

    const userMap = new Map<string, {
      userId: string;
      userName: string;
    }>();

    this.currentAssignments.forEach(assignment => {

      if (!assignment.assignedUserId) {
        return;
      }

      const user = this.users.find(
        u => u.userId === assignment.assignedUserId
      );

      userMap.set(
        assignment.assignedUserId,
        {
          userId: assignment.assignedUserId,
          userName: user
            ? this.userDisplayName(user)
            : assignment.assignedUserName ?? ''
        }
      );

    });

    this.assignmentUserOptions =
      Array.from(userMap.values())
        .sort((a, b) =>
          a.userName.localeCompare(b.userName)
        );

    const statuses = [
      ...new Set(
        this.currentAssignments
          .map(x => x.assignmentStatusName)
          .filter(Boolean)
      )
    ];

    this.assignmentStatusOptions =
      statuses
        .sort()
        .map(statusName => ({
          statusName
        }));
  }

  get areAllTestCasesSelected():
    boolean {

    return (
      this.selectableVisibleTestCases.length > 0 &&
      this.selectableVisibleTestCases.every(
        testCase =>
          this.isTestCaseSelected(
            testCase.testCaseId
          )
      )
    );
  }
}
