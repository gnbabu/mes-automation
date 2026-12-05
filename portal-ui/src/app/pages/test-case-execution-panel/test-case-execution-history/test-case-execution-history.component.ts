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
  IExecutionHistoryScreenshot,
  IExecutionHistoryStats,
  IExecutionHistoryStepLog,
  IMyRelease,
  ITestCaseExecutionDetails,
  ITestCaseExecutionHistoryItem,
  ITestCaseExecutionHistoryPage
} from '@interfaces';

import { BreadcrumbComponent } from
  'app/core/components/breadcrumb/breadcrumb.component';

import { DataGridComponent } from
  'app/core/components/data-grid/data-grid.component';

@Component({
  selector: 'app-test-case-execution-history',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    BreadcrumbComponent,
    DataGridComponent
  ],
  templateUrl: './test-case-execution-history.component.html',
  styleUrl: './test-case-execution-history.component.css'
})
export class TestCaseExecutionHistoryComponent implements OnInit, OnDestroy {
  testCaseAssignmentId!: number;

  @ViewChild('executionIdTemplate', { static: true })
  executionIdTemplate!: TemplateRef<any>;

  @ViewChild('browserTemplate', { static: true })
  browserTemplate!: TemplateRef<any>;

  @ViewChild('executionStatusTemplate', { static: true })
  executionStatusTemplate!: TemplateRef<any>;

  @ViewChild('historyActionsTemplate', { static: true })
  historyActionsTemplate!: TemplateRef<any>;

  @ViewChild('stepScreenshotTemplate', { static: true })
  stepScreenshotTemplate!: TemplateRef<any>;

  historyColumns: GridColumn[] = [];

  executions: ITestCaseExecutionHistoryItem[] = [];

  filteredExecutions: ITestCaseExecutionHistoryItem[] = [];

  selectedExecution: ITestCaseExecutionHistoryItem | null = null;

  lastUpdated: Date | null = null;

  historyFilter: IExecutionHistoryFilter = {
    status: '',
    browser: '',
    dateRange: '30',
    searchText: ''
  };

  screenshotThumbnailUrls: Record<number, string> = {};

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

  activeDetailsTab:
    | 'stepLogs'
    | 'screenshots'
    | 'runInformation' = 'stepLogs';

  selectedExecutionDetails: ITestCaseExecutionDetails | null = null;

  stepLogColumns: GridColumn[] = [];

  testCase: IAssignedTestCase | null = null;
  environment: IExecutionEnvironment | null = null;
  release: IMyRelease | null = null;

  isLoadingHistory = false;
  historyLoadFailed = false;

  executionStats: IExecutionHistoryStats = {
    totalRuns: 0,
    passed: 0,
    failed: 0,
    running: 0
  };

  selectedScreenshotUrl: string | null = null;
  selectedScreenshotName: string | null = null;
  isLoadingScreenshot = false;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private location: Location,
    private testCaseExecutionService:
      TestCaseExecutionService,
    private toaster: CommonToasterService
  ) {}

  ngOnInit(): void {
    this.loadRouteData();
    this.setupHistoryColumns();
    this.setupStepLogColumns();
    this.loadExecutionHistory();
  }

  ngOnDestroy(): void {
    this.clearScreenshotUrl();
    this.clearScreenshotThumbnails();
  }

  refreshExecutionHistory(): void {
    if (this.isLoadingHistory) {
      return;
    }

    this.closeExecutionDetails();
    this.loadExecutionHistory();
  }

  viewStepScreenshot(
    stepLog: IExecutionHistoryStepLog
  ): void {

    if (!stepLog.screenshotId) {
      return;
    }

    this.loadScreenshot(
      stepLog.screenshotId,
      `Step ${stepLog.stepNumber ?? ''}`
    );
  }

  private applyHistoryResponse(
    response: ITestCaseExecutionHistoryPage
  ): void {
    this.executionStats = response.stats ?? {
      totalRuns: 0,
      passed: 0,
      failed: 0,
      running: 0
    };

    this.executions = response.executions ?? [];

    this.testCaseAssignmentId =
      response.assignment.testCaseAssignmentId;

    /*
    * Replace the router-state values with the authoritative
    * assignment information returned by the API.
    */
    this.testCase = {
      ...(this.testCase ?? {}),
      testCaseAssignmentId:
        response.assignment.testCaseAssignmentId,
      testCaseId:
        response.assignment.testCaseId,
      methodName:
        response.assignment.testCaseName,
      testCaseDescription:
        response.assignment.testCaseDescription ?? undefined,
      environment:
        response.assignment.environmentName
    } as IAssignedTestCase;

    this.environment = {
      environmentId:
        response.assignment.environmentId,
      environmentName:
        response.assignment.environmentName
    } as IExecutionEnvironment;

    this.release = {
      releaseId:
        response.assignment.releaseId,
      releaseName:
        response.assignment.releaseName,
      version:
        response.assignment.releaseVersion ?? '',
      environmentId:
        response.assignment.environmentId
    } as IMyRelease;

    this.applyHistoryFilters();
  }


  private loadExecutionHistory(): void {
    if (
      !Number.isInteger(this.testCaseAssignmentId) ||
      this.testCaseAssignmentId <= 0
    ) {
      return;
    }

    this.isLoadingHistory = true;
    this.historyLoadFailed = false;

    this.testCaseExecutionService
      .getExecutionHistoryPage(
        this.testCaseAssignmentId
      )
      .subscribe({
        next: (response) => {
          this.applyHistoryResponse(response);

          this.lastUpdated = new Date();
          this.isLoadingHistory = false;
        },
        error: (error) => {
          console.error(
            'Failed to load execution history:',
            error
          );

          this.isLoadingHistory = false;
          this.historyLoadFailed = true;

          this.executions = [];
          this.filteredExecutions = [];

          this.executionStats = {
            totalRuns: 0,
            passed: 0,
            failed: 0,
            running: 0
          };

          if (error?.status === 404) {
            this.toaster.error(
              'The test case assignment was not found or is not accessible.'
            );

            return;
          }

          this.toaster.error(
            'Failed to load execution history.'
          );
        }
      });
  }


  private loadRouteData(): void {
    const assignmentId =
      Number(this.route.snapshot.paramMap.get('testCaseAssignmentId'));

    if (!Number.isInteger(assignmentId) || assignmentId <= 0) {
      this.router.navigate(['/test-case-execution-panel']);
      return;
    }

    this.testCaseAssignmentId = assignmentId;

    const navigationState = history.state;

    this.testCase = navigationState?.testCase ?? null;
    this.environment = navigationState?.environment ?? null;
    this.release = navigationState?.release ?? null;
  }

  private setupStepLogColumns(): void {
    this.stepLogColumns = [
      {
        field: 'stepNumber',
        header: 'Step',
        sortable: false,
        width: '90px'
      },
      {
        field: 'description',
        header: 'Description',
        sortable: false
      },
      {
        field: 'durationDisplay',
        header: 'Duration',
        sortable: false,
        width: '140px'
      },
      {
        field: 'executionStatus',
        header: 'Result',
        sortable: false,
        cellTemplate: this.executionStatusTemplate,
        width: '150px'
      },
      {
        field: '',
        header: 'Screenshot',
        sortable: false,
        cellTemplate: this.stepScreenshotTemplate,
        width: '140px'
      }
    ];
  }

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

  onHistoryFilterChange(): void {
    this.applyHistoryFilters();
  }

  private applyHistoryFilters(): void {
    const searchText =
      this.historyFilter.searchText.trim().toLowerCase();

    this.filteredExecutions = this.executions.filter((execution) => {
      const matchesStatus =
        !this.historyFilter.status ||
        execution.executionStatus === this.historyFilter.status;

      const matchesBrowser =
        !this.historyFilter.browser ||
        execution.browser === this.historyFilter.browser;

      const matchesSearch =
        !searchText ||
        execution.executionDisplayId
          .toLowerCase()
          .includes(searchText) ||
        execution.executionId
          .toString()
          .includes(searchText);

      const matchesDateRange =
        this.isExecutionWithinDateRange(execution);

      return (
        matchesStatus &&
        matchesBrowser &&
        matchesSearch &&
        matchesDateRange
      );
    });
  }

  private isExecutionWithinDateRange(
    execution: ITestCaseExecutionHistoryItem
  ): boolean {
    if (
      this.historyFilter.dateRange === 'all' ||
      !execution.startedAt
    ) {
      return true;
    }

    const numberOfDays = Number(this.historyFilter.dateRange);

    if (!Number.isFinite(numberOfDays)) {
      return true;
    }

    const startedAt = new Date(execution.startedAt);

    if (Number.isNaN(startedAt.getTime())) {
      return false;
    }

    const cutoffDate = new Date();

    cutoffDate.setDate(
      cutoffDate.getDate() - numberOfDays
    );

    return startedAt >= cutoffDate;
  }

  selectExecution(
    execution: ITestCaseExecutionHistoryItem
  ): void {

    this.selectedExecution = execution;
    this.activeDetailsTab = 'stepLogs';

    this.selectedExecutionDetails = null;

    this.testCaseExecutionService
      .getExecutionHistoryDetails(
        execution.executionId
      )
      .subscribe({
        next: (details) => {

          this.selectedExecutionDetails = details;

        },

        error: (error) => {

          console.error(
            'Failed to load execution details:',
            error
          );

          this.selectedExecution = null;
          this.selectedExecutionDetails = null;

          this.toaster.error(
            'Failed to load execution details.'
          );
        }
      });
  }

  private clearScreenshotThumbnails(): void {

    Object.values(
      this.screenshotThumbnailUrls
    ).forEach((url) => {
      URL.revokeObjectURL(url);
    });

    this.screenshotThumbnailUrls = {};
  }

  private loadScreenshotThumbnails(): void {

    const screenshots =
      this.selectedExecutionDetails?.screenshots ?? [];

    screenshots.forEach((screenshot) => {

      const screenshotId =
        screenshot.executionScreenshotId;

      // Already downloaded
      if (this.screenshotThumbnailUrls[screenshotId]) {
        return;
      }

      this.testCaseExecutionService
        .getExecutionScreenshot(screenshotId)
        .subscribe({
          next: (blob) => {

            const objectUrl =
              URL.createObjectURL(blob);

            this.screenshotThumbnailUrls = {
              ...this.screenshotThumbnailUrls,
              [screenshotId]: objectUrl
            };
          },

          error: (error) => {
            console.error(
              `Failed to load screenshot ${screenshotId}:`,
              error
            );
          }
        });
    });
  }


  setDetailsTab(
    tab: 'stepLogs' | 'screenshots' | 'runInformation'
  ): void {

    this.activeDetailsTab = tab;

    if (tab === 'screenshots') {
      this.loadScreenshotThumbnails();
    }
  }

  closeExecutionDetails(): void {
    this.clearScreenshotThumbnails();
    this.selectedExecution = null;
    this.selectedExecutionDetails = null;
    this.activeDetailsTab = 'stepLogs';
  }

  viewExecutionScreenshot(
    screenshot: IExecutionHistoryScreenshot
  ): void {

    this.loadScreenshot(
      screenshot.executionScreenshotId,
      screenshot.fileName
    );
  }

  closeScreenshotPreview(): void {
    this.clearScreenshotUrl();
    this.selectedScreenshotName = null;
  }

  private clearScreenshotUrl(): void {
    if (this.selectedScreenshotUrl) {
      URL.revokeObjectURL(
        this.selectedScreenshotUrl
      );

      this.selectedScreenshotUrl = null;
    }
  }

  private loadScreenshot(
    executionScreenshotId: number,
    name?: string
  ): void {

    this.isLoadingScreenshot = true;

    this.testCaseExecutionService
      .getExecutionScreenshot(executionScreenshotId)
      .subscribe({
        next: (blob) => {

          this.clearScreenshotUrl();

          this.selectedScreenshotUrl =
            URL.createObjectURL(blob);

          this.selectedScreenshotName =
            name || 'Execution Screenshot';

          this.isLoadingScreenshot = false;
        },

        error: (error) => {

          console.error(
            'Failed to load execution screenshot:',
            error
          );

          this.isLoadingScreenshot = false;

          this.toaster.error(
            'Failed to load execution screenshot.'
          );
        }
      });
  }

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
      },
      {
        field: '',
        header: 'Actions',
        sortable: false,
        cellTemplate: this.historyActionsTemplate,
        width: '150px'
      }
    ];
  }

  backToTestCases(): void {
    this.location.back();
  }

  openExecutionHistoryHelp(): void {
    alert('Test Case Execution History');
  }
}