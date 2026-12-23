import { CommonModule } from '@angular/common';
import {
  Component,
  OnDestroy,
  OnInit,
  TemplateRef,
  ViewChild
} from '@angular/core';
import { Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import {
  GridColumn,
  IAssignedTestCase,
  ILoginUserModel,
  ITestScreenshot,
  IMyRelease,
  IExecutionEnvironment,
  INavigation,
  IReleaseExecutionGrid,
  IReleaseRunNowRequest,
  ITestSuiteRunNowRequest,
  ITestSuiteExecutionGrid,
  IExecutionDashboardStats,
  IPaginationParams
} from '@interfaces';
import {
  AuthService,
  CommonToasterService,
  ConfirmService,
  EnvironmentService,
  LoginUserService,
  ScreenshotService,
  TestCaseExecutionLogsService,
  TestCaseExecutionService,
  NavigationService
} from '@services';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { DataGridComponent } from 'app/core/components/data-grid/data-grid.component';
import { ConfirmDialogComponent } from 'app/core/modals/confirm-dialog/confirm-dialog.component';
import { ScheduleTestcasesDialogComponent } from './schedule-testcases-dialog/schedule-testcases-dialog.component';
import {
  RunNowContext,
  RunNowDialogComponent
} from './run-now-dialog/run-now-dialog.component';
import { TestScreenshotGalleryComponent } from './test-case-execution-history/components/test-screenshot-gallery/test-screenshot-gallery.component';
import { ExecutionLogsDialogComponent } from 'app/common-modals/execution-logs-dialog/execution-logs-dialog.component';
import { pairBadgeTextColor } from 'app/core/utils/badge-class.util';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

@Component({
  selector: 'app-test-case-execution',
  imports: [
    AppDropdownComponent,
    CommonModule,
    FormsModule,
    DataGridComponent,
    ScheduleTestcasesDialogComponent,
    RunNowDialogComponent,
    TestScreenshotGalleryComponent,
    ExecutionLogsDialogComponent,
    BreadcrumbComponent
  ],
  standalone: true,
  templateUrl: './test-case-execution-panel.component.html',
  styleUrl: './test-case-execution-panel.component.css',
})
export class TestCaseExecutionPanelComponent implements OnInit, OnDestroy {
  constructor(
    private authService: AuthService,
    private toaster: CommonToasterService,
    private confirmService: ConfirmService,
    private testCaseExecutionService: TestCaseExecutionService,
    private screenshotService: ScreenshotService,
    private executionLogsService: TestCaseExecutionLogsService,
    private environmentService: EnvironmentService,
    private loginUserService: LoginUserService,
    private router: Router,
    private navigationService: NavigationService
  ) { }

  @ViewChild('testCaseIdTemplate', { static: true })
  testCaseIdTemplate!: TemplateRef<any>;

  @ViewChild('priorityTemplate', { static: true })
  priorityTemplate!: TemplateRef<any>;

  @ViewChild('statusTemplate', { static: true })
  statusTemplate!: TemplateRef<any>;

  @ViewChild('actionsTemplate', { static: true })
  actionsTemplate!: TemplateRef<any>;

  @ViewChild('confirmDialog') confirmDialog!: ConfirmDialogComponent;

  @ViewChild('scheduleDialog')
  scheduleDialog!: ScheduleTestcasesDialogComponent;

  @ViewChild('runNowDialog')
  runNowDialog!: RunNowDialogComponent;

  @ViewChild(TestScreenshotGalleryComponent)
  gallery!: TestScreenshotGalleryComponent;

  @ViewChild('logsDialog')
  executionLogsDialog!: ExecutionLogsDialogComponent;

  @ViewChild('releaseLifecycleTemplate', { static: true })
  releaseLifecycleTemplate!: TemplateRef<any>;

  @ViewChild('releaseActionsTemplate', { static: true })
  releaseActionsTemplate!: TemplateRef<any>;

  @ViewChild('releaseAssignmentTemplate', { static: true })
  releaseAssignmentTemplate!: TemplateRef<any>;

  @ViewChild('testSuiteLifecycleTemplate', { static: true })
  testSuiteLifecycleTemplate!: TemplateRef<any>;

  @ViewChild('testSuiteAssignmentTemplate', { static: true })
  testSuiteAssignmentTemplate!: TemplateRef<any>;

  @ViewChild('testSuiteActionsTemplate', { static: true })
  testSuiteActionsTemplate!: TemplateRef<any>;

  @ViewChild('releaseGrid')
  releaseGrid?: DataGridComponent;

  @ViewChild('testSuiteGrid')
  testSuiteGrid?: DataGridComponent;

  @ViewChild('testCaseGrid')
  testCaseGrid?: DataGridComponent;

  environmentOptions: IExecutionEnvironment[] = [];
  selectedEnvironment: IExecutionEnvironment | null = null;
  permission?: INavigation;

  releasePagination: IPaginationParams = {
    pageNumber: 1,
    pageSize: 10,
    sortField: 'releaseName',
    sortDirection: 'ASC'
  };

  testSuitePagination: IPaginationParams = {
    pageNumber: 1,
    pageSize: 10,
    sortField: 'releaseName',
    sortDirection: 'ASC'
  };

  testCasePagination: IPaginationParams = {
    pageNumber: 1,
    pageSize: 10,
    sortField: 'methodName',
    sortDirection: 'ASC'
  };

  releaseTotalRecords = 0;
  testSuiteTotalRecords = 0;
  testCaseTotalRecords = 0;

  // Preserve selections across pages.
  private selectedReleaseMap =
    new Map<number, IReleaseExecutionGrid>();

  private selectedTestSuiteMap =
    new Map<string, ITestSuiteExecutionGrid>();

  private selectedTestCaseMap =
    new Map<number, IAssignedTestCase>();

  private releaseRequestId = 0;
  private testSuiteRequestId = 0;
  private testCaseRequestId = 0;


  activeExecutionTab:
    | 'release'
    | 'testSuite'
    | 'testCase' = 'testCase';

  releaseStats = {
    total: 0,
    pending: 0,
    completed: 0
  };

  testSuiteStats = {
    total: 0,
    pending: 0,
    completed: 0
  };

  private readonly executionTabStorageKey =
    'automationPortal.executionPanel.activeTab';

  releases: IMyRelease[] = [];
  releaseFilterOptions: IMyRelease[] = [];
  selectedReleaseFilter: IMyRelease | null = null;
  releaseExecutionData: IReleaseExecutionGrid[] = [];

  testSuiteExecutionData: ITestSuiteExecutionGrid[] = [];

  selectedReleases: IReleaseExecutionGrid[] = [];

  selectedTestSuites: ITestSuiteExecutionGrid[] = [];

  columns: GridColumn[] = [];
  releaseColumns: GridColumn[] = [];
  testSuiteColumns: GridColumn[] = [];

  testCases: IAssignedTestCase[] = [];
  selectedTestCases: IAssignedTestCase[] = [];
  screenshots: ITestScreenshot[] = [];

  stats = {
    totalAssigned: 0,
    pendingExecution: 0,
    completed: 0,
  };

  refreshInterval: any = null;
  isUserPerformingAction = false;
  refreshSeconds = 10; // every 10 seconds
  lastUpdated: Date | null = null;

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'TEST_CASE_EXECUTION_PANEL'
      );

    if (!this.permission?.canView) {

      this.toaster.error(
        'You do not have permission to access this page.'
      );

      this.router.navigate([
        '/dashboard'
      ]);

      return;
    }

    const savedTab = sessionStorage.getItem(
      this.executionTabStorageKey
    );

    if (
      savedTab === 'release' ||
      savedTab === 'testSuite' ||
      savedTab === 'testCase'
    ) {
      this.activeExecutionTab = savedTab;
    }

    this.loadEnvironments();
    this.setupColumns();
    this.setupReleaseColumns();
    this.setupTestSuiteColumns();
    this.startAutoRefresh();
  }

  isReleaseSelectable = (
    row: IReleaseExecutionGrid
  ): boolean => {

    return (
      this.permission?.canExecute === true &&
      row.releaseLifecycle === 'Active'
    );

  };

  loadReleaseDashboardStats(): void {

    const environmentId =
      this.selectedEnvironment?.environmentId;

    if (!environmentId) {
      this.releaseStats = {
        total: 0,
        pending: 0,
        completed: 0
      };

      return;
    }

    this.testCaseExecutionService
      .getExecutionDashboardStats(environmentId, 1)
      .subscribe({

        next: (stats: IExecutionDashboardStats) => {

          if (
            this.selectedEnvironment?.environmentId !==
            environmentId
          ) {
            return;
          }

          this.releaseStats = {
            total: stats.total,
            pending: stats.pending,
            completed: stats.completed
          };

        },

        error: (err) => {

          console.error(
            'Failed to load release dashboard statistics:',
            err
          );

          if (
            this.selectedEnvironment?.environmentId ===
            environmentId
          ) {
            this.releaseStats = {
              total: 0,
              pending: 0,
              completed: 0
            };
          }

        }

      });

  }

  isTestSuiteSelectable = (
    row: ITestSuiteExecutionGrid
  ): boolean => {

    return (
      this.permission?.canExecute === true &&
      row.releaseLifecycle === 'Active'
    );

  };

  get releaseGridData(): IReleaseExecutionGrid[] {

    return this.releaseExecutionData;

  }

  setupTestSuiteColumns(): void {

    this.testSuiteColumns = [
      {
        field: 'testSuiteName',
        header: 'Test Suite',
        sortable: true
      },
      {
        field: 'version',
        header: 'Version',
        sortable: true
      },
      {
        field: 'releaseName',
        header: 'Release',
        sortable: true
      },
      {
        field: 'releaseVersion',
        header: 'Release Version',
        sortable: true
      },
      {
        field: 'releaseLifecycle',
        header: 'Lifecycle',
        sortable: true,
        cellTemplate: this.testSuiteLifecycleTemplate
      },
      {
        field: 'testCaseCount',
        header: 'Test Cases',
        sortable: true
      },
      {
        field: 'assignedToMeCount',
        header: 'Assigned to Me',
        sortable: true,
        cellTemplate: this.testSuiteAssignmentTemplate
      },
      {
        field: '',
        header: 'Actions',
        sortable: false,
        cellTemplate: this.testSuiteActionsTemplate,
        width: '300px'
      }
    ];

  }

  get testSuiteGridData(): ITestSuiteExecutionGrid[] {
    return this.testSuiteExecutionData;
  }

  async onReleaseRunNow(
    release: IReleaseExecutionGrid
  ): Promise<void> {

    if (!this.permission?.canExecute) {
      this.toaster.error(
        'You do not have permission to execute releases.'
      );
      return;
    }

    if (release.releaseLifecycle !== 'Active') {
      this.toaster.error(
        `This release is ${release.releaseLifecycle}. New executions are disabled.`
      );
      return;
    }

    const confirmed = await this.confirmService.confirm(
      'Run Release',
      `Are you sure you want to execute the entire release "${release.releaseName}"?`
    );

    if (!confirmed) {
      return;
    }

    this.openRunNowDialog(
      {
        executionType: 'Release',

        environmentName:
          this.selectedEnvironment?.environmentName,

        releaseName: release.releaseName,

        releaseVersion: release.version
      },
      (browser) => {

        const payload: IReleaseRunNowRequest = {
          releaseId: release.releaseId,
          browser
        };

        this.testCaseExecutionService
          .releaseRunNow(payload)
          .subscribe({
            next: () => {
              this.toaster.success(
                'Release added to execution queue.'
              );

              this.loadReleaseExecutionGrid();
            },

            error: (err) => {
              console.error(
                'Failed to queue release:',
                err
              );

              this.toaster.error(
                'Failed to queue release execution.'
              );
            }
          });

      }
    );

  }

  loadReleaseExecutionGrid(): void {

    const environmentId =
      this.selectedEnvironment?.environmentId;

    const requestId = ++this.releaseRequestId;

    if (!environmentId) {
      this.releaseExecutionData = [];
      this.releaseTotalRecords = 0;
      return;
    }

    const pagination = {
      ...this.releasePagination
    };

    this.testCaseExecutionService
      .getReleaseExecutionGrid(
        environmentId,
        pagination
      )
      .subscribe({

        next: (result) => {

          if (
            requestId !== this.releaseRequestId ||
            this.selectedEnvironment?.environmentId !== environmentId
          ) {
            return;
          }

          this.releaseTotalRecords =
            result.totalRecords;

          const totalPages = Math.max(
            1,
            Math.ceil(
              this.releaseTotalRecords /
              this.releasePagination.pageSize
            )
          );

          if (this.releasePagination.pageNumber > totalPages) {

            this.releasePagination.pageNumber = totalPages;

            if (this.releaseGrid) {
              this.releaseGrid.currentPage = totalPages;
            }

            this.loadReleaseExecutionGrid();

            return;
          }

          this.releaseExecutionData =
            (result.data || []).map(row => {

              const selected =
                this.selectedReleaseMap.get(row.releaseId);

              if (
                selected &&
                this.isReleaseSelectable(row)
              ) {
                this.selectedReleaseMap.set(
                  row.releaseId,
                  row
                );
              } else {
                this.selectedReleaseMap.delete(
                  row.releaseId
                );
              }

              return {
                ...row,
                selected:
                  this.selectedReleaseMap.has(row.releaseId)
              };
            });

          this.selectedReleases =
            Array.from(this.selectedReleaseMap.values());
        },

        error: (err) => {

          if (requestId !== this.releaseRequestId) {
            return;
          }

          console.error(
            'Failed to load release execution grid:',
            err
          );

          this.releaseExecutionData = [];
        }

      });
  }

  setExecutionTab(
    tab: 'release' | 'testSuite' | 'testCase'
  ): void {

    this.activeExecutionTab = tab;

    sessionStorage.setItem(
      this.executionTabStorageKey,
      tab
    );

    switch (tab) {

      case 'release':

        this.loadReleaseExecutionGrid();
        this.loadReleaseDashboardStats();

        break;

      case 'testSuite':

        this.loadTestSuiteExecutionGrid();
        this.loadTestSuiteDashboardStats();

        break;

      case 'testCase':

        this.loadAssignedTestCases();
        this.loadReleases();

        break;

    }

    this.lastUpdated = new Date();

  }

  setupReleaseColumns(): void {

    this.releaseColumns = [
      {
        field: 'releaseName',
        header: 'Release',
        sortable: true
      },
      {
        field: 'version',
        header: 'Version',
        sortable: true
      },
      {
        field: 'releaseLifecycle',
        header: 'Lifecycle',
        sortable: true,
        cellTemplate: this.releaseLifecycleTemplate
      },
      {
        field: 'testSuiteCount',
        header: 'Test Suites',
        sortable: true
      },
      {
        field: 'testCaseCount',
        header: 'Test Cases',
        sortable: true
      },
      {
        field: 'assignedToMeCount',
        header: 'Assigned to Me',
        sortable: true,
        cellTemplate: this.releaseAssignmentTemplate
      },
      {
        field: '',
        header: 'Actions',
        sortable: false,
        cellTemplate: this.releaseActionsTemplate,
        width: '300px'
      }
    ];

  }

  startAutoRefresh(): void {

    this.refreshInterval = setInterval(() => {

      if (this.isUserPerformingAction) {
        return;
      }

      switch (this.activeExecutionTab) {

        case 'release':

          this.loadReleaseExecutionGrid();
          this.loadReleaseDashboardStats();

          break;

        case 'testSuite':

          this.loadTestSuiteExecutionGrid();
          this.loadTestSuiteDashboardStats();

          break;

        case 'testCase':

          this.loadAssignedTestCases();
          this.loadReleases();

          break;

      }

      this.lastUpdated = new Date();

    }, this.refreshSeconds * 1000);

  }

  loadEnvironments() {
    this.testCaseExecutionService
      .getMyEnvironments()
      .subscribe({
        next: (envs) => {

          this.environmentOptions = envs || [];

          if (this.environmentOptions.length > 0) {
            this.onEnvironmentChange(
              this.environmentOptions[0]
            );
          }
        },
        error: (err) => {
          console.error(
            'Failed to load environments',
            err
          );
        }
      });
  }

  onViewExecutionHistory(testCase: IAssignedTestCase): void {
    this.router.navigate(
      [
        '/test-case-execution-panel',
        'history',
        testCase.testCaseAssignmentId
      ],
      {
        state: {
          testCase,
          environment: this.selectedEnvironment,
          release: this.selectedReleaseFilter
        }
      }
    );
  }

  onEnvironmentChange(
    environment: IExecutionEnvironment | null
  ) {
    this.selectedEnvironment = environment;
    this.releasePagination.pageNumber = 1;
    this.testSuitePagination.pageNumber = 1;
    this.testCasePagination.pageNumber = 1;

    this.releaseTotalRecords = 0;
    this.testSuiteTotalRecords = 0;
    this.testCaseTotalRecords = 0;

    this.selectedReleaseMap.clear();
    this.selectedTestSuiteMap.clear();
    this.selectedTestCaseMap.clear();

    this.selectedReleases = [];
    this.selectedTestSuites = [];
    this.selectedTestCases = [];
    this.releaseStats = {
      total: 0,
      pending: 0,
      completed: 0
    };

    this.testSuiteStats = {
      total: 0,
      pending: 0,
      completed: 0
    };
    this.releaseExecutionData = [];
    this.testSuiteExecutionData = [];
    this.selectedTestCases = [];
    this.selectedTestSuites = [];
    this.selectedTestCases = [];

    if (!environment) {

      this.releases = [];
      this.releaseFilterOptions = [];
      this.selectedReleaseFilter = null;

      this.testCases = [];
      this.resetStats();

      return;
    }

    this.loadReleaseExecutionGrid();
    this.loadTestSuiteExecutionGrid();
    this.loadReleaseDashboardStats();
    this.loadTestSuiteDashboardStats();
    this.testCaseExecutionService
      .getReleasesByEnvironment(
        environment.environmentId
      )
      .subscribe({
        next: (releases) => {

          this.releases = releases || [];
          this.buildReleaseFilterOptions();

          if (
            this.releaseFilterOptions.length > 0
          ) {
            this.onReleaseFilterChange(
              this.releaseFilterOptions[0]
            );
          }
        }
      });
  }

  loadTestSuiteExecutionGrid(): void {

    const environmentId =
      this.selectedEnvironment?.environmentId;

    const requestId = ++this.testSuiteRequestId;

    if (!environmentId) {
      this.testSuiteExecutionData = [];
      this.testSuiteTotalRecords = 0;
      return;
    }

    const pagination = {
      ...this.testSuitePagination
    };

    this.testCaseExecutionService
      .getTestSuiteExecutionGrid(
        environmentId,
        pagination
      )
      .subscribe({

        next: (result) => {

          if (
            requestId !== this.testSuiteRequestId ||
            this.selectedEnvironment?.environmentId !== environmentId
          ) {
            return;
          }

          this.testSuiteTotalRecords =
            result.totalRecords;

          const totalPages = Math.max(
            1,
            Math.ceil(
              this.testSuiteTotalRecords /
              this.testSuitePagination.pageSize
            )
          );

          if (this.testSuitePagination.pageNumber > totalPages) {

            this.testSuitePagination.pageNumber = totalPages;

            if (this.testSuiteGrid) {
              this.testSuiteGrid.currentPage = totalPages;
            }

            this.loadTestSuiteExecutionGrid();

            return;
          }

          this.testSuiteExecutionData =
            (result.data || []).map(row => {

              const key =
                `${row.releaseId}:${row.testSuiteId}`;

              const selected =
                this.selectedTestSuiteMap.get(key);

              if (
                selected &&
                this.isTestSuiteSelectable(row)
              ) {
                this.selectedTestSuiteMap.set(key, row);
              } else {
                this.selectedTestSuiteMap.delete(key);
              }

              return {
                ...row,
                selected:
                  this.selectedTestSuiteMap.has(key)
              };
            });

          this.selectedTestSuites =
            Array.from(this.selectedTestSuiteMap.values());
        },

        error: (err) => {

          if (requestId !== this.testSuiteRequestId) {
            return;
          }

          console.error(
            'Failed to load test suite execution grid:',
            err
          );

          this.testSuiteExecutionData = [];
        }

      });
  }

  stopAutoRefresh() {
    if (this.refreshInterval) {
      clearInterval(this.refreshInterval);
      this.refreshInterval = null;
    }
  }

  loadReleases() {
    if (!this.selectedEnvironment) {
      return;
    }

    this.testCaseExecutionService
      .getReleasesByEnvironment(
        this.selectedEnvironment.environmentId
      )
      .subscribe({
        next: (releases) => {
          this.releases = releases || [];
          this.buildReleaseFilterOptions();

          if (this.selectedReleaseFilter) {
            this.selectedReleaseFilter =
              this.releases.find(
                r => r.releaseId === this.selectedReleaseFilter?.releaseId
              ) ?? null;
          }
        },
        error: (err) =>
          console.error(
            'Failed to refresh releases:',
            err
          )
      });
  }

  buildReleaseFilterOptions() {
    this.releaseFilterOptions = [...this.releases];
  }

  onReleaseFilterChange(
    release: IMyRelease | null
  ) {
    this.selectedReleaseFilter = release;
    this.testCasePagination.pageNumber = 1;
    this.testCaseTotalRecords = 0;

    this.selectedTestCaseMap.clear();
    this.selectedTestCases = [];
    this.selectedTestCases = [];

    if (!release) {
      this.testCases = [];
      this.resetStats();
      return;
    }

    this.loadAssignedTestCases();

    this.testCaseExecutionService
      .getReleaseSummary(release.releaseId)
      .subscribe({
        next: (summary) => {
          this.stats = {
            totalAssigned: summary.totalAssigned,
            pendingExecution: summary.pendingExecution,
            completed: summary.completed
          };
        },
        error: (err) => {
          console.error(
            'Failed to load release summary:',
            err
          );

          this.resetStats();
        }
      });
  }

  isReleaseActive(): boolean {
    return this.selectedReleaseFilter?.releaseLifecycle === 'Active';
  }

  canExecuteTests(): boolean {
    return (
      !!this.permission?.canExecute &&
      this.isReleaseActive()
    );
  }

  // Same convention as release-management.component.ts's statusPillClass, so the
  // lifecycle badge here matches the color used everywhere else in the app.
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

  loadAssignedTestCases(): void {

    const releaseId =
      this.selectedReleaseFilter?.releaseId;

    const requestId = ++this.testCaseRequestId;

    if (!releaseId) {
      this.testCases = [];
      this.testCaseTotalRecords = 0;
      return;
    }

    const pagination = {
      ...this.testCasePagination
    };

    this.testCaseExecutionService
      .getReleaseTestCases(
        releaseId,
        pagination
      )
      .subscribe({

        next: (result) => {

          if (
            requestId !== this.testCaseRequestId ||
            this.selectedReleaseFilter?.releaseId !== releaseId
          ) {
            return;
          }

          this.testCaseTotalRecords =
            result.totalRecords;

          const totalPages = Math.max(
            1,
            Math.ceil(
              this.testCaseTotalRecords /
              this.testCasePagination.pageSize
            )
          );

          if (this.testCasePagination.pageNumber > totalPages) {

            this.testCasePagination.pageNumber = totalPages;

            if (this.testCaseGrid) {
              this.testCaseGrid.currentPage = totalPages;
            }

            this.loadAssignedTestCases();

            return;
          }

          this.testCases =
            (result.data || []).map(row => {

              const id =
                row.testCaseAssignmentId;

              const selected =
                this.selectedTestCaseMap.get(id);

              if (
                selected &&
                this.isTestCaseSelectable(row)
              ) {
                this.selectedTestCaseMap.set(id, row);
              } else {
                this.selectedTestCaseMap.delete(id);
              }

              return {
                ...row,
                selected:
                  this.selectedTestCaseMap.has(id)
              };
            });

          this.selectedTestCases =
            Array.from(this.selectedTestCaseMap.values());
        },

        error: (err) => {

          if (requestId !== this.testCaseRequestId) {
            return;
          }

          console.error(
            'Failed to load test cases:',
            err
          );

          this.testCases = [];
        }

      });
  }

  onSelectionChanged(selectedRows: IAssignedTestCase[]) { }

  setupColumns() {
    this.columns = [
      {
        field: 'testCaseId',
        header: 'Test Case ID',
        sortable: false,
        cellTemplate: this.testCaseIdTemplate,
      },
      {
        field: 'methodName',
        header: 'Test Case Name',
        sortable: true,
      },
      {
        field: 'testCaseDescription',
        header: 'Description',
        sortable: true,
      },
      {
        field: 'environment',
        header: 'Environment',
        sortable: false,
      },
      {
        field: 'priority',
        header: 'Priority',
        sortable: true,
        cellTemplate: this.priorityTemplate,
      },
      {
        field: 'testCaseStatus',
        header: 'Status',
        sortable: false,
        cellTemplate: this.statusTemplate,
      },
      {
        field: '',
        header: 'Actions',
        sortable: false,
        cellTemplate: this.actionsTemplate, // 🔥 new template
        // 180px was never actually enforced before the shared grid started honoring
        // col.width - once it was, it turned out to be too narrow for "Run Now" +
        // "Schedule" + the two conditional screenshot/logs icons side by side, so the
        // column's own flex-wrap safety net (added for genuinely narrow tablet views)
        // was kicking in on desktop too, where there's actually plenty of room. 300px
        // comfortably fits all four on one line; flex-wrap remains as a fallback only
        // for narrower table views.
        width: '300px',
      },
    ];
  }

  getBadgeClass(status?: string): string {
    switch (status) {
      case 'Assigned':
        return pairBadgeTextColor('bg-primary');

      case 'Queued':
        return 'bg-light text-dark border';

      case 'Scheduled':
        return pairBadgeTextColor('bg-info');

      case 'InProgress':
        return pairBadgeTextColor('bg-warning');

      case 'Passed':
        return pairBadgeTextColor('bg-success');

      case 'Failed':
        return pairBadgeTextColor('bg-danger');

      case 'Cancelled':
        return pairBadgeTextColor('bg-dark');

      case 'Skipped':
        return pairBadgeTextColor('bg-secondary');

      case 'Inconclusive':
        return pairBadgeTextColor('bg-warning');

      default:
        return 'bg-light text-dark border';
    }
  }

  resetStats() {
    this.stats = {
      totalAssigned: 0,
      pendingExecution: 0,
      completed: 0,
    };
  }

  async onRunNow(testCase: IAssignedTestCase) {
    if (!this.canExecuteTests()) {
      this.toaster.error(this.getBlockedExecutionMessage());
      return;
    }

    this.isUserPerformingAction = true;

    const confirmed = await this.confirmService.confirm(
      'Run Test Case',
      this.isRetry(testCase)
        ? `This test case previously ${testCase.testCaseStatus?.toLowerCase()}. Run it again?`
        : `Are you sure you want to run Test Case "${testCase.testCaseId}" now?`,
    );

    if (!confirmed) {
      this.isUserPerformingAction = false;
      return;
    }

    // Always opens the Run Now dialog now, to offer Browser selection (Chrome/Edge) in
    // every case - the Login User field inside it stays conditional on the target
    // environment requiring authentication, same as before this change.
    this.openRunNowDialog(
      {
        testCaseName:
          testCase.methodName,

        testCaseId:
          testCase.testCaseId,

        environmentName:
          this.selectedEnvironment
            ?.environmentName
          ?? testCase.environment,

        releaseName:
          this.selectedReleaseFilter
            ?.releaseName,

        releaseVersion:
          this.selectedReleaseFilter
            ?.version
      },

      (browser) => {
        const payload = {
          releaseId: this.selectedReleaseFilter?.releaseId!,
          testCaseAssignmentId: testCase.testCaseAssignmentId,
          browser
        };

        this.testCaseExecutionService.singleRunNow(payload).subscribe({
          next: () => {
            this.toaster.success('Test case added to execution queue.');
            this.loadAssignedTestCases();
            this.isUserPerformingAction = false; // resume refresh
          },
          error: () => {
            this.toaster.error('Failed to queue test case.');
            this.isUserPerformingAction = false;
          },
        });
      },
    );
  }

  // Always opens runNowDialog now, to offer Browser selection (Chrome/Edge) in every
  // case - previously skipped entirely (defaulting to a hard-coded 'Chrome' with no
  // login user) whenever the target environment didn't require authentication. When it
  // does require authentication, resolves the current user's own configured login
  // credentials (self-service - only ever their own, never someone else's, see
  //  and passes them to the dialog so its Login User field is shown/required;
  // otherwise the dialog opens with an empty login user list (field hidden, same as
  // before). If auth is required but the current user has no credential configured yet,
  // calls onBlocked instead of ever opening the dialog - there is nothing to select, so
  // a soft/disabled dialog would just be confusing.
  private openRunNowDialog(
    context: RunNowContext,
    onProceed: (browser: string) => void
  ): void {
    this.runNowDialog.open(
      context,
      (data) => {
        onProceed(data.browser);
      }
    );
  }

  combineDateAndTime(date: string, time: string): Date {
    const dateObj = new Date(date);
    const [hours, minutes] = time.split(':').map(Number);

    dateObj.setHours(hours);
    dateObj.setMinutes(minutes);
    dateObj.setSeconds(0);
    dateObj.setMilliseconds(0);

    return dateObj;
  }

  private formatLocalDateTime(date: Date): string {
    const pad = (n: number) => n.toString().padStart(2, '0');

    const year = date.getFullYear();
    const month = pad(date.getMonth() + 1);
    const day = pad(date.getDate());

    const hours = pad(date.getHours());
    const minutes = pad(date.getMinutes());
    const seconds = pad(date.getSeconds());

    // ISO without timezone — .NET accepts this perfectly
    return `${year}-${month}-${day}T${hours}:${minutes}:${seconds}`;
  }

  onSchedule(testCase: IAssignedTestCase) {

    if (!this.canExecuteTests()) {
      this.toaster.error(this.getBlockedExecutionMessage());
      return;
    }

    this.router.navigate(
      ['/recurring-schedules/new'],
      {
        state: {
          executionTypeId: 3,
          preselectedTargetIds: [
            testCase.testCaseId
          ],
          returnToTestExecution: true
        }
      }
    );
  }

  async onBulkRunNow() {
    if (!this.canExecuteTests()) {
      this.toaster.error(this.getBlockedExecutionMessage());
      return;
    }

    this.isUserPerformingAction = true;

    if (!this.selectedTestCases.length) {
      this.isUserPerformingAction = false;
      return;
    }

    const testCaseIds = this.selectedTestCases
      .map((t) => t.testCaseId)
      .join(', ');

    const confirmed = await this.confirmService.confirm(
      'Bulk Run Now',
      `Are you sure you want to run these test cases?\n\n${testCaseIds}`,
    );

    if (!confirmed) {
      this.isUserPerformingAction = false;
      return;
    }

    // Bulk actions are already scoped to a single selectedAssignment/
    // selectedReleaseFilter (one environment) - one shared Login User/Browser
    // selection is applied to every queued item in the batch.
    this.openRunNowDialog(
      {
        testCaseName:
          `${this.selectedTestCases.length} test cases selected`,

        testCaseId:
          null,

        environmentName:
          this.selectedEnvironment
            ?.environmentName,

        releaseName:
          this.selectedReleaseFilter
            ?.releaseName,

        releaseVersion:
          this.selectedReleaseFilter
            ?.version
      },

      (browser) => {
        const payload = {
          releaseId: this.selectedReleaseFilter?.releaseId!,
          testCaseAssignmentIds: this.selectedTestCases.map(
            (t) => t.testCaseAssignmentId,
          ),
          browser
        };

        this.testCaseExecutionService.bulkRunNow(payload).subscribe({
          next: () => {
            this.toaster.success('Selected test cases queued successfully.');
            this.loadAssignedTestCases();
            this.isUserPerformingAction = false;
          },
          error: () => {
            this.toaster.error('Failed to queue test cases.');
            this.isUserPerformingAction = false;
          },
        });
      },
    );
  }


  onBulkSchedule() {

    if (!this.canExecuteTests()) {
      this.toaster.error(this.getBlockedExecutionMessage());
      return;
    }

    if (!this.selectedTestCases.length) {
      return;
    }

    this.router.navigate(
      ['/recurring-schedules/new'],
      {
        state: {
          executionTypeId: 3,
          preselectedTargetIds:
            this.selectedTestCases.map(
              x => x.testCaseId
            ),
          returnToTestExecution: true
        }
      }
    );
  }

  // Checks the selected assignment's Release's environment - if it requires
  // authentication, resolves the current user's own configured login credentials
  // (self-service, see ) for the Schedule dialog's dropdown. Returns an empty
  // array via onReady otherwise, in which case ScheduleTestcasesDialogComponent shows no
  // Login User field at all - matches today's behavior exactly for any environment that
  // doesn't need auth. If auth is required but the current user has no credential
  // configured for it yet, calls onBlocked instead - never opens the Schedule dialog
  // with an empty list, since ScheduleTestcasesDialogComponent would otherwise silently
  // let the schedule proceed without ever asking for a Login User at all.
  private resolveLoginUsersForSchedule(
    onReady: (loginUsers: ILoginUserModel[]) => void,
    onBlocked: () => void,
  ): void {
    const environmentId = this.selectedReleaseFilter?.environmentId;
    if (!environmentId) {
      onReady([]);
      return;
    }

    this.environmentService.getById(environmentId).subscribe({
      next: (env) => {
        if (!env.requiresAuthentication || env.enableSso) {
          onReady([]);
          return;
        }

        this.loginUserService.getMineForEnvironment(environmentId).subscribe({
          next: (loginUsers) => {
            if (!loginUsers.some((lu) => lu.isActive)) {
              onBlocked();
              return;
            }
            onReady(loginUsers);
          },
          error: (err) => {
            console.error('Failed to load login users:', err);
            onBlocked();
          },
        });
      },
      error: (err) => {
        console.error('Failed to load environment:', err);
        onReady([]);
      },
    });
  }

  // Arrow function (not a regular method) so `this` stays bound to the component
  // instance even when DataGridComponent invokes it directly as a plain callback
  // (via [rowSelectableFn]) without preserving the calling context.
  //
  // Failed/Cancelled/Skipped/Inconclusive are deliberately NOT locked (unlike Passed) -
  // confirmed the backend (usp_SingleRunTestCaseNow and its bulk/schedule equivalents)
  // has no server-side status check at all and already unconditionally supports
  // re-queuing regardless of current status, so this was purely a frontend restriction
  // with no way to retry a non-passing result short of a full Assignment "Reset" (which
  // wipes every test case in the assignment, including ones that already passed). Passed
  // stays locked deliberately - there's no real need to casually re-run a good result,
  // and doing so risks overwriting it with a later false failure for no benefit; a
  // genuine, deliberate need to re-verify later is already served by the existing Reset
  // path. Queued/Scheduled/InProgress stay locked too - a test actively in-flight
  // shouldn't be re-queued on top of itself.
  isTestCaseSelectable = (row: any): boolean => {
    const disabledStatuses = ['Queued', 'Scheduled', 'InProgress', 'Passed'];

    return (
      !disabledStatuses.includes(row.testCaseStatus ?? '') &&
      this.canExecuteTests()
    );
  };

  // True for a test case that already has a non-passing result - used to adjust the
  // confirm() wording so it's clear a "Run Now"/"Schedule" click on one of these rows is
  // a retry, not a first run.
  private isRetry(testCase: IAssignedTestCase): boolean {
    return ['Failed', 'Cancelled', 'Skipped', 'Inconclusive'].includes(
      testCase.testCaseStatus ?? '',
    );
  }

  private getBlockedExecutionMessage(): string {

    if (!this.permission?.canExecute) {
      return 'You have read-only access and cannot run or schedule test executions.';
    }

    return `This release is ${this.selectedReleaseFilter?.releaseLifecycle}. New executions are disabled.`;
  }

  ngOnDestroy(): void {
    this.stopAutoRefresh();
  }

  onViewScreenshots(testCase: any) {
    this.screenshotService
      .getScreenshotsByAssignmentTestCaseIdAsync(testCase.assignmentTestCaseId)
      .subscribe({
        next: (res) => {
          this.screenshots = res;

          // Wait for child to receive input and render modal DOM
          setTimeout(() => {
            this.gallery?.open();
          }, 150);
        },
        error: (err) => console.error('Failed to load screenshots:', err),
      });
  }

  onViewLogs(row: any) {
    this.executionLogsService
      .getTestCaseLogs(row.assignmentId, row.assignmentTestCaseId)
      .subscribe((logs) => {
        //this.executionLogsDialog.open(logs);
      });
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Test Case Execution Panel');
  }

  onViewReleaseExecutionHistory(
    release: IReleaseExecutionGrid
  ): void {

    this.router.navigate(
      [
        '/test-case-execution-panel',
        'release-history',
        release.releaseId
      ],
      {
        state: {
          release,
          environment: this.selectedEnvironment
        }
      }
    );

  }

  async onTestSuiteRunNow(
    testSuite: ITestSuiteExecutionGrid
  ): Promise<void> {

    if (!this.permission?.canExecute) {

      this.toaster.error(
        'You do not have permission to execute test suites.'
      );

      return;
    }

    if (testSuite.releaseLifecycle !== 'Active') {

      this.toaster.error(
        `This release is ${testSuite.releaseLifecycle}. ` +
        'New executions are disabled.'
      );

      return;
    }

    this.isUserPerformingAction = true;

    const confirmed =
      await this.confirmService.confirm(
        'Run Test Suite',
        `Are you sure you want to execute the test suite ` +
        `"${testSuite.testSuiteName}"?`
      );

    if (!confirmed) {

      this.isUserPerformingAction = false;

      return;
    }

    this.openRunNowDialog(
      {
        executionType: 'TestSuite',

        testSuiteName:
          testSuite.testSuiteName,

        testSuiteId:
          testSuite.testSuiteId,

        environmentName:
          this.selectedEnvironment?.environmentName,

        releaseName:
          testSuite.releaseName,

        releaseVersion:
          testSuite.releaseVersion
      },

      (browser) => {

        const payload: ITestSuiteRunNowRequest = {

          testSuiteId:
            testSuite.testSuiteId,

          releaseId:
            testSuite.releaseId,

          browser

        };

        this.testCaseExecutionService
          .testSuiteRunNow(payload)
          .subscribe({

            next: () => {

              this.toaster.success(
                'Test suite added to execution queue.'
              );

              this.loadTestSuiteExecutionGrid();

              this.isUserPerformingAction = false;

            },

            error: (err) => {

              console.error(
                'Failed to queue test suite:',
                err
              );

              this.toaster.error(
                'Failed to queue test suite execution.'
              );

              this.isUserPerformingAction = false;

            }

          });

      }
    );

  }

  onScheduleRelease(release: IReleaseExecutionGrid): void {

    if (!this.permission?.canExecute) {
      return;
    }

    if (release.releaseLifecycle !== 'Active') {
      return;
    }

    this.router.navigate(
      ['/recurring-schedules/new'],
      {
        state: {
          executionTypeId: 1,
          preselectedTargetIds: [release.releaseId],
          preselectedEnvironmentId: release.environmentId,
          returnToTestExecution: true
        }
      }
    );

  }

  onScheduleTestSuite(
    testSuite: ITestSuiteExecutionGrid
  ): void {

    if (!this.permission?.canExecute) {

      this.toaster.error(
        'You do not have permission to schedule test suites.'
      );

      return;
    }

    if (testSuite.releaseLifecycle !== 'Active') {

      this.toaster.error(
        `This release is ${testSuite.releaseLifecycle}. ` +
        'New schedules are disabled.'
      );

      return;
    }

    this.router.navigate(
      ['/recurring-schedules/new'],
      {
        state: {

          executionTypeId: 2,

          preselectedTargetIds: [
            testSuite.testSuiteId
          ],

          preselectedEnvironmentId:
            testSuite.environmentId,

          /*
           * Preserve the Release context because the
           * same Test Suite may belong to more than
           * one Release.
           */
          preselectedReleaseId:
            testSuite.releaseId,

          returnToTestExecution: true

        }
      }
    );

  }

  loadTestSuiteDashboardStats(): void {

    const environmentId =
      this.selectedEnvironment?.environmentId;

    if (!environmentId) {
      this.testSuiteStats = {
        total: 0,
        pending: 0,
        completed: 0
      };

      return;
    }

    this.testCaseExecutionService
      .getExecutionDashboardStats(environmentId, 2)
      .subscribe({

        next: (stats: IExecutionDashboardStats) => {

          if (
            this.selectedEnvironment?.environmentId !==
            environmentId
          ) {
            return;
          }

          this.testSuiteStats = {
            total: stats.total,
            pending: stats.pending,
            completed: stats.completed
          };

        },

        error: (err) => {

          console.error(
            'Failed to load test suite dashboard statistics:',
            err
          );

          if (
            this.selectedEnvironment?.environmentId ===
            environmentId
          ) {
            this.testSuiteStats = {
              total: 0,
              pending: 0,
              completed: 0
            };
          }

        }

      });

  }

  onViewTestSuiteExecutionHistory(
    testSuite: ITestSuiteExecutionGrid
  ): void {

    this.router.navigate(
      [
        '/test-case-execution-panel',
        'test-suite-history',
        testSuite.testSuiteId
      ],
      {
        state: {

          testSuite,

          environment:
            this.selectedEnvironment

        }
      }
    );



  }

  fetchReleasePage = (
    page: number,
    size: number,
    sort?: string,
    dir?: 'asc' | 'desc'
  ): void => {

    this.releasePagination = {
      pageNumber: page,
      pageSize: size,
      sortField: sort || 'releaseName',
      sortDirection:
        dir === 'desc' ? 'DESC' : 'ASC'
    };

    this.loadReleaseExecutionGrid();
  };


  fetchTestSuitePage = (
    page: number,
    size: number,
    sort?: string,
    dir?: 'asc' | 'desc'
  ): void => {

    this.testSuitePagination = {
      pageNumber: page,
      pageSize: size,
      sortField: sort || 'releaseName',
      sortDirection:
        dir === 'desc' ? 'DESC' : 'ASC'
    };

    this.loadTestSuiteExecutionGrid();
  };


  fetchTestCasePage = (
    page: number,
    size: number,
    sort?: string,
    dir?: 'asc' | 'desc'
  ): void => {

    this.testCasePagination = {
      pageNumber: page,
      pageSize: size,
      sortField: sort || 'methodName',
      sortDirection:
        dir === 'desc' ? 'DESC' : 'ASC'
    };

    this.loadAssignedTestCases();
  };

  onReleaseSelectionChanged(
    rows: IReleaseExecutionGrid[]
  ): void {

    const currentIds = new Set(
      this.releaseExecutionData.map(x => x.releaseId)
    );

    for (const id of currentIds) {
      this.selectedReleaseMap.delete(id);
    }

    for (const row of rows) {
      if (this.isReleaseSelectable(row)) {
        this.selectedReleaseMap.set(row.releaseId, row);
      }
    }

    this.selectedReleases =
      Array.from(this.selectedReleaseMap.values());
  }


  onTestSuiteSelectionChanged(
    rows: ITestSuiteExecutionGrid[]
  ): void {

    const getKey = (row: ITestSuiteExecutionGrid) =>
      `${row.releaseId}:${row.testSuiteId}`;

    const currentKeys = new Set(
      this.testSuiteExecutionData.map(getKey)
    );

    for (const key of currentKeys) {
      this.selectedTestSuiteMap.delete(key);
    }

    for (const row of rows) {
      if (this.isTestSuiteSelectable(row)) {
        this.selectedTestSuiteMap.set(getKey(row), row);
      }
    }

    this.selectedTestSuites =
      Array.from(this.selectedTestSuiteMap.values());
  }


  onTestCaseSelectionChanged(
    rows: IAssignedTestCase[]
  ): void {

    const currentIds = new Set(
      this.testCases.map(x => x.testCaseAssignmentId)
    );

    for (const id of currentIds) {
      this.selectedTestCaseMap.delete(id);
    }

    for (const row of rows) {
      if (this.isTestCaseSelectable(row)) {
        this.selectedTestCaseMap.set(
          row.testCaseAssignmentId,
          row
        );
      }
    }

    this.selectedTestCases =
      Array.from(this.selectedTestCaseMap.values());
  }


}
