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
  ITestCaseExecutionHistoryPage,
  IExecutionHistoryByTypePage,
  IExecutionHistoryByTypeItem,
  IExecutionHistoryEntity,
  IExecutionVideo,
  IExecutionHistoryQuery
} from '@interfaces';

import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';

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

  historyPagination: IExecutionHistoryQuery = {
    pageNumber: 1,
    pageSize: 5,
    sortField: 'startedAt',
    sortDirection: 'DESC',
    dateRange: '30'
  };

  historyTotalRecords = 0;

  private historyRequestId = 0;

  private historySearchSubject = new Subject<string>();

  @ViewChild('historyGrid')
  historyGrid?: DataGridComponent;


  historyColumns: GridColumn[] = [];

  executions: ITestCaseExecutionHistoryItem[] = [];

  filteredExecutions: ITestCaseExecutionHistoryItem[] = [];

  selectedExecution: ITestCaseExecutionHistoryItem | null = null;

  lastUpdated: Date | null = null;

  executionType: 'release' | 'testSuite' | 'testCase' = 'testCase';

  executionEntityId: number = 0;

  historyEntity: IExecutionHistoryEntity | null = null;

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
    | 'videos'
    | 'runInformation' = 'stepLogs';

  selectedExecutionDetails: ITestCaseExecutionDetails | null = null;

  stepLogColumns: GridColumn[] = [];

  testCase: IAssignedTestCase | null = null;
  environment: IExecutionEnvironment | null = null;
  release: IMyRelease | null = null;

  isLoadingHistory = false;
  historyLoadFailed = false;

  executionVideos: IExecutionVideo[] = [];

  executionVideoCount = 0;

  selectedVideo: IExecutionVideo | null = null;

  selectedVideoUrl: string | null = null;

  isLoadingVideos = false;

  isLoadingVideo = false;

  videoLoadFailed = false;

  private videoRequestId = 0;
  private videoCountRequestId = 0;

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
  ) { }

  ngOnInit(): void {

    this.loadRouteData();

    this.setupHistoryColumns();
    this.setupStepLogColumns();

    this.historySearchSubject
      .pipe(
        debounceTime(350),
        distinctUntilChanged()
      )
      .subscribe(() => {

        this.resetHistoryPagination();
        this.loadExecutionHistory();

      });

    this.loadExecutionHistory();

  }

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


  ngOnDestroy(): void {

    this.historyRequestId++;

    this.historySearchSubject.complete();

    this.clearScreenshotUrl();

    this.clearScreenshotThumbnails();

    this.clearVideoState();

  }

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

          this.historyTotalRecords =
            response.totalRecords;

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

      sortField: sort || 'startedAt',

      sortDirection:
        dir === 'asc' ? 'ASC' : 'DESC'

    };

    this.loadExecutionHistory();

  };


  private loadRouteData(): void {

    const routeConfig =
      this.route.snapshot.routeConfig?.path ?? '';

    if (routeConfig.includes('release-history')) {

      this.executionType = 'release';

      this.executionEntityId = Number(
        this.route.snapshot.paramMap.get('releaseId')
      );

    }
    else if (routeConfig.includes('test-suite-history')) {

      this.executionType = 'testSuite';

      this.executionEntityId = Number(
        this.route.snapshot.paramMap.get('testSuiteId')
      );

    }
    else {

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

    this.resetHistoryPagination();

    this.loadExecutionHistory();

  }

  selectExecution(
    execution: ITestCaseExecutionHistoryItem
  ): void {

    if (this.executionType !== 'testCase') {
      this.toaster.error(
        'Release and Test Suite execution details are not available yet.'
      );
      return;
    }
    this.clearVideoState();
    this.selectedExecution = execution;
    this.activeDetailsTab = 'stepLogs';
    this.loadExecutionVideoCount();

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
    tab: 'stepLogs' | 'screenshots' | 'videos' | 'runInformation'
  ): void {
    this.activeDetailsTab = tab;

    if (tab === 'screenshots') {
      this.loadScreenshotThumbnails();
    }

    if (tab === 'videos') {
      this.loadExecutionVideos();
    } else {
      this.clearVideoUrl();
      this.selectedVideo = null;
    }
  }

  closeExecutionDetails(): void {
    this.clearVideoState();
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

    if (this.executionType === 'testCase') {

      this.historyColumns.push({
        field: '',
        header: 'Actions',
        sortable: false,
        cellTemplate: this.historyActionsTemplate,
        width: '150px'
      });

    }
  }

  backToTestCases(): void {
    this.location.back();
  }

  openExecutionHistoryHelp(): void {
    alert('Test Case Execution History');
  }

  private resetHistoryPagination(): void {

    this.historyPagination.pageNumber = 1;

    if (this.historyGrid) {
      this.historyGrid.currentPage = 1;
    }

  }

  onHistorySearchChange(value: string): void {

    this.historySearchSubject.next(value);

  }

  private loadExecutionVideos(): void {
    if (!this.selectedExecution) {
      return;
    }

    const executionId = this.selectedExecution.executionId;
    const requestId = ++this.videoRequestId;

    this.isLoadingVideos = true;
    this.videoLoadFailed = false;
    this.executionVideos = [];

    this.testCaseExecutionService
      .getExecutionVideos(executionId)
      .subscribe({
        next: (videos) => {
          if (
            requestId !== this.videoRequestId ||
            this.selectedExecution?.executionId !== executionId
          ) {
            return;
          }

          this.executionVideos = videos ?? [];

          this.executionVideoCount = this.executionVideos.length;

          this.isLoadingVideos = false;
        },

        error: (error) => {
          if (requestId !== this.videoRequestId) {
            return;
          }

          console.error(
            'Failed to load execution videos:',
            error
          );

          this.isLoadingVideos = false;
          this.videoLoadFailed = true;

          this.toaster.error(
            'Failed to load execution videos.'
          );
        }
      });
  }

  viewExecutionVideo(video: IExecutionVideo): void {
    this.clearVideoUrl();

    this.selectedVideo = video;
    this.isLoadingVideo = true;

    const requestId = ++this.videoRequestId;

    this.testCaseExecutionService
      .getExecutionVideo(video.executionVideoId)
      .subscribe({
        next: (blob) => {
          if (
            requestId !== this.videoRequestId ||
            this.selectedVideo?.executionVideoId !==
            video.executionVideoId
          ) {
            return;
          }

          this.selectedVideoUrl = URL.createObjectURL(blob);
          this.isLoadingVideo = false;
        },

        error: (error) => {
          if (requestId !== this.videoRequestId) {
            return;
          }

          console.error(
            'Failed to load execution video:',
            error
          );

          this.isLoadingVideo = false;

          this.toaster.error(
            'Failed to load execution video.'
          );
        }
      });
  }

  private clearVideoUrl(): void {
    if (this.selectedVideoUrl) {
      URL.revokeObjectURL(this.selectedVideoUrl);
      this.selectedVideoUrl = null;
    }
  }

  private clearVideoState(): void {
    this.videoRequestId++;
    this.videoCountRequestId++;
    this.clearVideoUrl();

    this.executionVideos = [];
    this.selectedVideo = null;

    this.isLoadingVideos = false;
    this.isLoadingVideo = false;
    this.videoLoadFailed = false;
    this.executionVideoCount = 0;
  }
}