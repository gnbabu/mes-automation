import { CommonModule, Location } from '@angular/common';

import {
  Component,
  OnDestroy,
  OnInit,
  TemplateRef,
  ViewChild
} from '@angular/core';

import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import {
  CommonToasterService,
  TestCaseExecutionService
} from '@services';

import {
  GridColumn,
  IAssignedTestCase,
  IExecutionEnvironment,
  IExecutionHistoryFilter,
  IExecutionHistoryStats,
  IMyRelease,
  ITestCaseExecutionDetails,
  ITestCaseExecutionHistoryItem,
  IExecutionHistoryByTypePage,
  IExecutionHistoryEntity,
  IExecutionHistoryQuery,
  IExecutionHistoryDetails,
  IExecutionHistoryTestCase
} from '@interfaces';

import {
  Subject,
  debounceTime,
  distinctUntilChanged,
  takeUntil
} from 'rxjs';

import { BreadcrumbComponent } from
  'app/core/components/breadcrumb/breadcrumb.component';

import { DataGridComponent } from
  'app/core/components/data-grid/data-grid.component';

import { ExecutionSummaryComponent } from
  './components/execution-summary/execution-summary.component';

import { ExecutionStatisticsComponent } from
  './components/execution-statistics/execution-statistics.component';

import { ExecutionDetailsComponent } from
  './components/execution-details/execution-details.component';

import { ExecutionFlowComponent } from
  './components/execution-flow/execution-flow.component';

@Component({
  selector: 'app-test-case-execution-history',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    BreadcrumbComponent,
    DataGridComponent,
    ExecutionSummaryComponent,
    ExecutionStatisticsComponent,
    ExecutionDetailsComponent,
    ExecutionFlowComponent
  ],
  templateUrl: './test-case-execution-history.component.html',
  styleUrl: './test-case-execution-history.component.css'
})
export class TestCaseExecutionHistoryComponent
  implements OnInit, OnDestroy {

  testCaseAssignmentId!: number;

  // ======================================================
  // GRID TEMPLATES
  // ======================================================

  @ViewChild('executionIdTemplate', { static: true })
  executionIdTemplate!: TemplateRef<any>;

  @ViewChild('browserTemplate', { static: true })
  browserTemplate!: TemplateRef<any>;

  @ViewChild('executionStatusTemplate', { static: true })
  executionStatusTemplate!: TemplateRef<any>;

  @ViewChild('historyActionsTemplate', { static: true })
  historyActionsTemplate!: TemplateRef<any>;

  @ViewChild('historyGrid')
  historyGrid?: DataGridComponent;

  historyColumns: GridColumn[] = [];

  // ======================================================
  // EXECUTION CONTEXT
  // ======================================================

  executionType: 'release' | 'testSuite' | 'testCase' = 'testCase';

  executionEntityId = 0;

  historyEntity: IExecutionHistoryEntity | null = null;

  testCase: IAssignedTestCase | null = null;
  environment: IExecutionEnvironment | null = null;
  release: IMyRelease | null = null;

  selectedExecutionFlow: IExecutionHistoryDetails | null = null;

  selectedFlowTestCase: IExecutionHistoryTestCase | null = null;

  selectedFlowTestCaseDetails: ITestCaseExecutionDetails | null = null;

  isLoadingFlowTestCaseDetails = false;

  private flowTestCaseDetailsRequestId = 0;

  isLoadingExecutionDetails = false;

  // ======================================================
  // HISTORY PAGINATION
  // ======================================================

  historyPagination: IExecutionHistoryQuery = {
    pageNumber: 1,
    pageSize: 5,
    sortField: 'executionId',
    sortDirection: 'DESC',
    dateRange: '30'
  };

  historyTotalRecords = 0;

  private historyRequestId = 0;

  // ======================================================
  // HISTORY FILTERS
  // ======================================================

  historyFilter: IExecutionHistoryFilter = {
    status: '',
    browser: '',
    dateRange: '30',
    searchText: ''
  };

  statusOptions = [
    { value: '', label: 'All statuses' },
    { value: 'Queued', label: 'Queued' },
    { value: 'Scheduled', label: 'Scheduled' },
    { value: 'InProgress', label: 'Running' },
    { value: 'Passed', label: 'Passed' },
    { value: 'Failed', label: 'Failed' },
    { value: 'Cancelled', label: 'Cancelled' },
    { value: 'Skipped', label: 'Skipped' },
    { value: 'Inconclusive', label: 'Inconclusive' }
  ];

  browserOptions = [
    { value: '', label: 'All browsers' },
    { value: 'Chrome', label: 'Chrome' },
    { value: 'Edge', label: 'Edge' },
    { value: 'Firefox', label: 'Firefox' }
  ];

  dateRangeOptions = [
    { value: '7', label: 'Last 7 days' },
    { value: '30', label: 'Last 30 days' },
    { value: '90', label: 'Last 90 days' },
    { value: 'all', label: 'All executions' }
  ];

  private historySearchSubject = new Subject<string>();

  private destroy$ = new Subject<void>();

  // ======================================================
  // HISTORY DATA
  // ======================================================

  executions: ITestCaseExecutionHistoryItem[] = [];

  filteredExecutions: ITestCaseExecutionHistoryItem[] = [];

  lastUpdated: Date | null = null;

  isLoadingHistory = false;

  historyLoadFailed = false;

  // ======================================================
  // EXECUTION STATISTICS
  // ======================================================

  executionStats: IExecutionHistoryStats = {
    totalRuns: 0,
    passed: 0,
    failed: 0,
    running: 0
  };

  // ======================================================
  // SELECTED EXECUTION
  // ======================================================

  selectedExecution: ITestCaseExecutionHistoryItem | null = null;

  selectedExecutionDetails: ITestCaseExecutionDetails | null = null;

  private detailsRequestId = 0;

  // ======================================================
  // VIDEO COUNT
  // ======================================================

  executionVideoCount = 0;

  private videoCountRequestId = 0;

  // ======================================================
  // CONSTRUCTOR
  // ======================================================

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private location: Location,
    private testCaseExecutionService: TestCaseExecutionService,
    private toaster: CommonToasterService
  ) { }

  // ======================================================
  // LIFECYCLE
  // ======================================================

  ngOnInit(): void {

    this.loadRouteData();

    this.setupHistoryColumns();

    this.historySearchSubject
      .pipe(
        debounceTime(350),
        distinctUntilChanged(),
        takeUntil(this.destroy$)
      )
      .subscribe(() => {

        this.resetHistoryPagination();

        this.loadExecutionHistory();

      });

    this.loadExecutionHistory();
  }

  ngOnDestroy(): void {

    this.historyRequestId++;
    this.detailsRequestId++;
    this.videoCountRequestId++;
    this.flowTestCaseDetailsRequestId++;

    this.destroy$.next();
    this.destroy$.complete();

    this.historySearchSubject.complete();
  }

  // ======================================================
  // PAGE TITLE
  // ======================================================

  get pageTitle(): string {

    switch (this.executionType) {

      case 'release':
        return 'Release Execution History';

      case 'testSuite':
        return 'Test Suite Execution History';

      default:
        return 'Test Case Execution History';
    }
  }

  get pageDescription(): string {

    switch (this.executionType) {

      case 'release':
        return 'Review previous release executions and their results.';

      case 'testSuite':
        return 'Review previous test suite executions and their results.';

      default:
        return 'Review previous runs, step logs, and screenshots for this assignment.';
    }
  }

  // ======================================================
  // ROUTE DATA
  // ======================================================

  private loadRouteData(): void {

    const routeConfig =
      this.route.snapshot.routeConfig?.path ?? '';

    if (routeConfig.includes('release-history')) {

      this.executionType = 'release';

      this.executionEntityId = Number(
        this.route.snapshot.paramMap.get('releaseId')
      );

    } else if (routeConfig.includes('test-suite-history')) {

      this.executionType = 'testSuite';

      this.executionEntityId = Number(
        this.route.snapshot.paramMap.get('testSuiteId')
      );

    } else {

      this.executionType = 'testCase';

      this.executionEntityId = Number(
        this.route.snapshot.paramMap.get('testCaseAssignmentId')
      );

      this.testCaseAssignmentId = this.executionEntityId;
    }

    if (
      !Number.isInteger(this.executionEntityId) ||
      this.executionEntityId <= 0
    ) {

      this.router.navigate([
        '/test-case-execution-panel'
      ]);

      return;
    }

    const navigationState = history.state;

    this.testCase = navigationState?.testCase ?? null;

    this.environment = navigationState?.environment ?? null;

    this.release = navigationState?.release ?? null;
  }

  // ======================================================
  // LOAD EXECUTION HISTORY
  // ======================================================

  private loadExecutionHistory(): void {

    if (
      !Number.isInteger(this.executionEntityId) ||
      this.executionEntityId <= 0
    ) {
      return;
    }

    const executionTypeId: 1 | 2 | 3 =
      this.executionType === 'release'
        ? 1
        : this.executionType === 'testSuite'
          ? 2
          : 3;

    const requestId = ++this.historyRequestId;

    const query: IExecutionHistoryQuery = {

      ...this.historyPagination,

      status: this.historyFilter.status || undefined,

      browser: this.historyFilter.browser || undefined,

      dateRange: this.historyFilter.dateRange as
        '7' | '30' | '90' | 'all',

      searchText:
        this.historyFilter.searchText.trim() || undefined
    };

    this.isLoadingHistory = true;
    this.historyLoadFailed = false;

    this.testCaseExecutionService
      .getExecutionHistoryByType(
        executionTypeId,
        this.executionEntityId,
        query
      )
      .subscribe({

        next: (response: IExecutionHistoryByTypePage) => {

          if (requestId !== this.historyRequestId) {
            return;
          }

          this.historyEntity = response.entity;

          this.executionStats = {
            totalRuns: response.stats.totalRuns,
            passed: response.stats.passed,
            failed: response.stats.failed,
            running: response.stats.running
          };

          this.executions = (
            response.executions || []
          ).map(execution => ({

            ...execution,

            testCaseAssignmentId:
              executionTypeId === 3
                ? this.executionEntityId
                : 0

          })) as ITestCaseExecutionHistoryItem[];

          this.filteredExecutions = this.executions;

          this.historyTotalRecords = response.totalRecords;

          const totalPages = Math.max(
            1,
            Math.ceil(
              this.historyTotalRecords /
              this.historyPagination.pageSize
            )
          );

          if (this.historyPagination.pageNumber > totalPages) {

            this.historyPagination.pageNumber = totalPages;

            if (this.historyGrid) {
              this.historyGrid.currentPage = totalPages;
            }

            this.loadExecutionHistory();

            return;
          }

          this.lastUpdated = new Date();

          this.isLoadingHistory = false;
        },

        error: (error) => {

          if (requestId !== this.historyRequestId) {
            return;
          }

          console.error(
            'Failed to load execution history:',
            error
          );

          this.isLoadingHistory = false;
          this.historyLoadFailed = true;

          this.executions = [];
          this.filteredExecutions = [];

          this.historyTotalRecords = 0;

          this.executionStats = {
            totalRuns: 0,
            passed: 0,
            failed: 0,
            running: 0
          };

          if (error?.status === 404) {

            this.toaster.error(
              'Execution history was not found or is not accessible.'
            );

            return;
          }

          this.toaster.error(
            'Failed to load execution history.'
          );
        }
      });
  }

  // ======================================================
  // SERVER-SIDE PAGINATION
  // ======================================================

  fetchHistoryPage = (
    page: number,
    size: number,
    sort?: string,
    dir?: 'asc' | 'desc'
  ): void => {

    this.historyPagination = {

      ...this.historyPagination,

      pageNumber: page,

      pageSize: size,

      sortField: sort || 'executionId',

      sortDirection:
        dir === 'asc' ? 'ASC' : 'DESC'
    };

    this.loadExecutionHistory();
  };

  private resetHistoryPagination(): void {

    this.historyPagination.pageNumber = 1;

    if (this.historyGrid) {
      this.historyGrid.currentPage = 1;
    }
  }

  // ======================================================
  // HISTORY FILTER EVENTS
  // ======================================================

  onHistoryFilterChange(): void {

    this.resetHistoryPagination();

    this.loadExecutionHistory();
  }

  onHistorySearchChange(value: string): void {

    this.historySearchSubject.next(value);
  }

  // ======================================================
  // REFRESH HISTORY
  // ======================================================

  refreshExecutionHistory(): void {

    if (this.isLoadingHistory) {
      return;
    }

    this.closeExecutionDetails();

    this.loadExecutionHistory();
  }

  // ======================================================
  // SELECT EXECUTION
  // ======================================================

  selectExecution(
    execution: ITestCaseExecutionHistoryItem
  ): void {

    this.closeExecutionDetails();

    this.selectedExecution = execution;

    this.isLoadingExecutionDetails = true;

    const executionId = execution.executionId;

    const requestId = ++this.detailsRequestId;

    /*
     * Individual Test Case execution:
     * preserve the existing details endpoint.
     */
    if (this.executionType === 'testCase') {

      this.loadExecutionVideoCount();

      this.testCaseExecutionService
        .getExecutionHistoryDetails(executionId)
        .subscribe({

          next: (details) => {

            if (requestId !== this.detailsRequestId) {
              return;
            }

            this.selectedExecutionDetails = details;

            this.isLoadingExecutionDetails = false;
          },

          error: (error) => {

            if (requestId !== this.detailsRequestId) {
              return;
            }

            console.error(
              'Failed to load Test Case execution details:',
              error
            );

            this.isLoadingExecutionDetails = false;

            this.closeExecutionDetails();

            this.toaster.error(
              'Failed to load Test Case execution details.'
            );
          }
        });

      return;
    }

    /*
     * Release / Test Suite execution:
     * retrieve the execution hierarchy.
     */
    this.testCaseExecutionService
      .getExecutionHistoryDetailsByType(executionId)
      .subscribe({

        next: (details) => {

          if (requestId !== this.detailsRequestId) {
            return;
          }

          this.selectedExecutionFlow = details;

          this.isLoadingExecutionDetails = false;
        },

        error: (error) => {

          if (requestId !== this.detailsRequestId) {
            return;
          }

          console.error(
            'Failed to load execution flow:',
            error
          );

          this.isLoadingExecutionDetails = false;

          this.closeExecutionDetails();

          this.toaster.error(
            'Failed to load Release/Test Suite execution details.'
          );
        }
      });
  }

  // ======================================================
  // CLOSE EXECUTION DETAILS
  // ======================================================

  closeExecutionDetails(): void {

    this.detailsRequestId++;
    this.videoCountRequestId++;

    this.selectedExecution = null;

    this.selectedExecutionDetails = null;

    this.selectedExecutionFlow = null;

    this.selectedFlowTestCase = null;

    this.executionVideoCount = 0;

    this.isLoadingExecutionDetails = false;

    this.closeFlowTestCaseDetails();
  }

  onFlowTestCaseSelected(
    testCase: IExecutionHistoryTestCase
  ): void {

    if (!this.selectedExecutionFlow) {
      return;
    }

    const executionId =
      this.selectedExecutionFlow.execution.executionId;

    const executionTestCaseId =
      testCase.executionTestCaseId;

    this.selectedFlowTestCase = testCase;

    this.selectedFlowTestCaseDetails = null;

    this.isLoadingFlowTestCaseDetails = true;

    const requestId =
      ++this.flowTestCaseDetailsRequestId;

    this.testCaseExecutionService
      .getChildTestCaseExecutionDetails(
        executionId,
        executionTestCaseId
      )
      .subscribe({

        next: details => {

          if (
            requestId !== this.flowTestCaseDetailsRequestId
          ) {
            return;
          }

          this.selectedFlowTestCaseDetails = details;

          this.isLoadingFlowTestCaseDetails = false;
        },

        error: error => {

          if (
            requestId !== this.flowTestCaseDetailsRequestId
          ) {
            return;
          }

          console.error(
            'Failed to load child Test Case execution details:',
            error
          );

          this.isLoadingFlowTestCaseDetails = false;

          this.selectedFlowTestCaseDetails = null;

          this.toaster.error(
            'Failed to load Test Case execution details.'
          );
        }
      });
  }

  closeFlowTestCaseDetails(): void {

    this.flowTestCaseDetailsRequestId++;

    this.selectedFlowTestCase = null;

    this.selectedFlowTestCaseDetails = null;

    this.isLoadingFlowTestCaseDetails = false;
  }

  // ======================================================
  // LOAD EXECUTION VIDEO COUNT
  // ======================================================

  private loadExecutionVideoCount(): void {

    if (!this.selectedExecution) {
      return;
    }

    const executionId = this.selectedExecution.executionId;

    const requestId = ++this.videoCountRequestId;

    this.testCaseExecutionService
      .getExecutionVideoCount(executionId)
      .subscribe({

        next: (response) => {

          if (
            requestId !== this.videoCountRequestId ||
            this.selectedExecution?.executionId !== executionId
          ) {
            return;
          }

          this.executionVideoCount = response.count ?? 0;
        },

        error: (error) => {

          if (
            requestId !== this.videoCountRequestId ||
            this.selectedExecution?.executionId !== executionId
          ) {
            return;
          }

          console.error(
            'Failed to load execution video count:',
            error
          );

          this.executionVideoCount = 0;
        }
      });
  }

  // ======================================================
  // HISTORY GRID COLUMNS
  // ======================================================

  private setupHistoryColumns(): void {

    this.historyColumns = [
      {
        field: 'executionDisplayId',
        header: 'Execution ID',
        sortable: true,
        cellTemplate: this.executionIdTemplate,
        width: '140px'
      },
      {
        field: 'startedAt',
        header: 'Started At',
        sortable: true,
        width: '190px'
      },
      {
        field: 'browser',
        header: 'Browser',
        sortable: true,
        cellTemplate: this.browserTemplate,
        width: '140px'
      },
      {
        field: 'environmentName',
        header: 'Environment',
        sortable: false,
        width: '160px'
      },
      {
        field: 'trigger',
        header: 'Trigger',
        sortable: true,
        width: '130px'
      },
      {
        field: 'executedBy',
        header: 'Executed By',
        sortable: true,
        width: '180px'
      },
      {
        field: 'durationDisplay',
        header: 'Duration',
        sortable: false,
        width: '120px'
      },
      {
        field: 'executionStatus',
        header: 'Status',
        sortable: true,
        cellTemplate: this.executionStatusTemplate,
        width: '140px'
      }
    ];

    this.historyColumns.push({
      field: '',
      header: 'Actions',
      sortable: false,
      cellTemplate: this.historyActionsTemplate,
      width: '150px'
    });
  }

  // ======================================================
  // GRID DISPLAY HELPERS
  // ======================================================

  getBrowserIconClass(browser?: string | null): string {

    switch ((browser || '').toLowerCase()) {

      case 'chrome':
        return 'bi bi-browser-chrome';

      case 'edge':
        return 'bi bi-browser-edge';

      case 'firefox':
        return 'bi bi-browser-firefox';

      default:
        return 'bi bi-globe';
    }
  }

  getExecutionStatusClass(status?: string | null): string {

    switch ((status || '').toLowerCase()) {

      case 'passed':
        return 'execution-status-passed';

      case 'failed':
        return 'execution-status-failed';

      case 'inprogress':
      case 'running':
        return 'execution-status-running';

      case 'queued':
        return 'execution-status-queued';

      case 'scheduled':
        return 'execution-status-scheduled';

      case 'cancelled':
        return 'execution-status-cancelled';

      case 'skipped':
        return 'execution-status-skipped';

      case 'inconclusive':
        return 'execution-status-inconclusive';

      default:
        return 'execution-status-default';
    }
  }

  getExecutionStatusText(status?: string | null): string {

    if (status === 'InProgress') {
      return 'Running';
    }

    return status || 'Unknown';
  }

  // ======================================================
  // NAVIGATION
  // ======================================================

  backToTestCases(): void {
    this.location.back();
  }

  openExecutionHistoryHelp(): void {
    alert('Test Case Execution History');
  }
}