import { CommonModule } from '@angular/common';
import {
  Component,
  OnDestroy,
  OnInit,
  TemplateRef,
  ViewChild,
} from '@angular/core';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

import {
  GridColumn,
  IDashboardExecutionLog,
  ITestScreenshot,
  IDashboardRelease,
  IDashboardExecutionOverview,
  IDashboardSummary,
  IDashboardExecutionDetails,
  IDashboardTrend,
  IDashboardResult,
  IDashboardEnvironment
} from '@interfaces';
import {
  NgApexchartsModule,
  ApexChart,
  ApexNonAxisChartSeries,
  ApexResponsive,
  ApexLegend,
  ApexDataLabels,
  ApexPlotOptions,
  ApexAxisChartSeries,
  ApexXAxis
} from 'ng-apexcharts';
import {
  AuthService,
  CommonToasterService,
  ScreenshotService,
  DashboardService
} from '@services';
import { DataGridComponent } from 'app/core/components/data-grid/data-grid.component';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { forkJoin, map } from 'rxjs';
import { TestScreenshotGalleryComponent } from '../test-case-execution-panel/test-case-execution-history/components/test-screenshot-gallery/test-screenshot-gallery.component';
import { ExecutionLogsViewerComponent } from 'app/common-components/execution-logs-viewer/execution-logs-viewer.component';
import { ExecutionLogsDialogComponent } from 'app/common-modals/execution-logs-dialog/execution-logs-dialog.component';
import { pairBadgeTextColor } from 'app/core/utils/badge-class.util';
import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';

export type DonutChartOptions = {
  series: ApexNonAxisChartSeries;
  chart: ApexChart;
  labels: string[];
  responsive: ApexResponsive[];
  legend: ApexLegend;
  dataLabels: ApexDataLabels;
  plotOptions: ApexPlotOptions;
};

export type TrendChartOptions = {
  series: ApexAxisChartSeries;
  chart: ApexChart;
  xaxis: ApexXAxis;
  legend: ApexLegend;
  dataLabels: ApexDataLabels;
};

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    AppDropdownComponent,
    DataGridComponent,
    TestScreenshotGalleryComponent,
    ExecutionLogsViewerComponent,
    ExecutionLogsDialogComponent,
    BreadcrumbComponent,
    NgApexchartsModule
  ],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css'],
})
export class DashboardComponent implements OnInit, OnDestroy {
  @ViewChild('testCaseIdTemplate', { static: true })
  testCaseIdTemplate!: TemplateRef<any>;

  @ViewChild('priorityTemplate', { static: true })
  priorityTemplate!: TemplateRef<any>;

  @ViewChild('statusTemplate', { static: true })
  statusTemplate!: TemplateRef<any>;

  @ViewChild('actionsTemplate', { static: true })
  actionsTemplate!: TemplateRef<any>;

  @ViewChild(TestScreenshotGalleryComponent)
  gallery!: TestScreenshotGalleryComponent;
  columns: GridColumn[] = [];
  pageSize = 10;

  screenshots: ITestScreenshot[] = [];

  releases: IDashboardRelease[] = [];

  selectedRelease: IDashboardRelease | null = null;

  summary: IDashboardSummary | null = null;

  executionOverview:
    IDashboardExecutionOverview | null = null;

  executionDetails:
    IDashboardExecutionDetails | null = null;

  executionTrend:
    IDashboardTrend[] = [];

  results:
    IDashboardResult[] = [];

  isLoading = false;

  environments: IDashboardEnvironment[] = [];

  selectedEnvironment:
    IDashboardEnvironment | null = null;

  // Testers see a personalized "My Results" view scoped to just their own assigned
  // test cases, instead of the full release-wide table Admin/Manager/Viewer see -
  // Viewers are deliberately excluded from this (see AuthService.isTester()) even
  // though the assignment UI doesn't technically prevent assigning one, since they're
  // meant to be read-only overseers, not executors. Computed client-side from data
  // already loaded for the release-wide view - no extra API call needed, since
  // IAssignedTestCase already carries assignedUserId per row.

  executionLogs:
    IDashboardExecutionLog[] = [];

  recentLogs:
    IDashboardExecutionLog[] = [];
  showFullLogs = false;

  // Freshness indicator - previously data was only ever as fresh as the last manual
  // Refresh click, with no indication of how stale it might be. lastUpdatedLabel ticks
  // forward on its own (tickTimer) independent of any actual data refresh, so "2
  // minutes ago" keeps advancing even if nothing new has happened. Separately,
  // pollTimer auto-refreshes the data itself, but only while the release is actually
  // "In Progress" - a Completed or Not Started release has nothing new to fetch, so
  // polling then would just be wasted requests.
  lastUpdatedAt: Date | null = null;
  lastUpdatedLabel = '—';
  private tickTimer?: ReturnType<typeof setInterval>;
  private readonly TICK_INTERVAL_MS = 15000;

  @ViewChild('logsDialog')
  executionLogsDialog!: ExecutionLogsDialogComponent;

  // You can add any logic for the dashboard component here if needed
  constructor(
    private authService: AuthService,
    private toaster: CommonToasterService,
    private screenshotService: ScreenshotService,
    private dashboardService: DashboardService
  ) { }

  ngOnInit(): void {

    this.loadEnvironments();

    this.setupColumns();

    this.tickTimer = setInterval(
      () => this.updateLastUpdatedLabel(),
      this.TICK_INTERVAL_MS
    );
  }

  loadEnvironments(): void {

    this.dashboardService
      .getEnvironments()
      .subscribe({
        next: (res) => {

          this.environments =
            res || [];

          if (
            this.environments.length > 0
          ) {

            this.onEnvironmentChange(
              this.environments[0]
            );
          }
        },

        error: () => {

          this.environments = [];

          this.toaster.error(
            'Unable to load environments.'
          );
        }
      });
  }

  onEnvironmentChange(
    environment:
      IDashboardEnvironment | null
  ): void {

    if (!environment) {
      return;
    }

    this.selectedEnvironment =
      environment;

    // Clear existing dashboard data
    this.selectedRelease = null;
    this.summary = null;
    this.executionOverview = null;
    this.executionDetails = null;
    this.executionTrend = [];
    this.results = [];
    this.executionLogs = [];
    this.recentLogs = [];

    this.selectedRelease = null;

    this.dashboardService
      .getReleasesByEnvironment(
        environment.environmentId
      )
      .subscribe({
        next: (res) => {

          this.releases =
            res || [];

          if (
            this.releases.length > 0
          ) {

            this.onReleaseChange(
              this.releases[0]
            );
          }
        },

        error: () => {

          this.releases = [];

          this.toaster.error(
            'Unable to load releases.'
          );
        }
      });
  }

  public donutChartOptions: Partial<DonutChartOptions> = {
    series: [0, 0, 0, 0, 0],
    chart: {
      type: 'donut',
      height: 320
    },
    labels: [
      'Passed',
      'Failed',
      'Skipped',
      'Running',
      'Not Started'
    ],
    legend: {
      position: 'bottom'
    },
    dataLabels: {
      enabled: true
    },
    plotOptions: {
      pie: {
        donut: {
          size: '65%'
        }
      }
    },
    responsive: [
      {
        breakpoint: 768,
        options: {
          chart: {
            height: 250
          }
        }
      }
    ]
  };

  public trendChartOptions: Partial<TrendChartOptions> = {
    series: [],
    chart: {
      type: 'line',
      height: 320,
      toolbar: {
        show: false
      }
    },
    xaxis: {
      categories: []
    },
    legend: {
      position: 'top'
    },
    dataLabels: {
      enabled: false
    }
  };

  setupColumns(): void {

    this.columns = [
      {
        field: 'testCaseId',
        header: 'Test Case ID'
      },
      {
        field: 'testCaseName',
        header: 'Test Case Name'
      },
      {
        field: 'testCaseDescription',
        header: 'Description'
      },
      {
        field: 'environmentName',
        header: 'Environment'
      },
      {
        field: 'assignmentStatus',
        header: 'Status'
      },
      {
        field: 'assignedUserName',
        header: 'Assigned To'
      },
      {
        field: 'durationSeconds',
        header: 'Duration'
      }
    ];
  }

  onReleaseChange(
    release: IDashboardRelease | null
  ): void {

    if (!release) {
      return;
    }

    this.selectedRelease = release;

    this.loadDashboard(
      release.releaseId
    );
  }

  loadDashboard(
    releaseId: number
  ): void {

    const environmentId =
      this.selectedEnvironment?.environmentId;

    if (!environmentId) {
      this.toaster.error(
        'Please select an environment.'
      );
      return;
    }

    this.isLoading = true;

    forkJoin({
    summary:
      this.dashboardService.getSummary(
        releaseId,
        environmentId
      ),

    executionOverview:
      this.dashboardService.getExecutionOverview(
        releaseId,
        environmentId
      ),

    executionDetails:
      this.dashboardService.getExecutionDetails(
        releaseId,
        environmentId
      ),

      trend:
        this.dashboardService.getExecutionTrend(
          releaseId,
          environmentId
        ),

    results:
      this.dashboardService.getResults(
        releaseId,
        environmentId
      ),

      logs:
        this.dashboardService.getExecutionLogs(
          releaseId,
          environmentId
        )
    })
      .subscribe({

        next: (res) => {

          this.summary =
            res.summary;

          this.executionOverview =
            res.executionOverview;

          this.donutChartOptions = {
            ...this.donutChartOptions,
            series: [
              res.executionOverview.passedTests,
              res.executionOverview.failedTests,
              res.executionOverview.skippedTests,
              res.executionOverview.runningTests,
              res.executionOverview.notStartedTests
            ]
          };

          this.executionDetails =
            res.executionDetails;

          this.executionTrend =
            res.trend;

          this.trendChartOptions = {
          ...this.trendChartOptions,

          series: [
            {
              name: 'Passed',
              data: res.trend.map(
                x => x.passedCount
              )
            },
            {
              name: 'Failed',
              data: res.trend.map(
                x => x.failedCount
              )
            },
            {
              name: 'Skipped',
              data: res.trend.map(
                x => x.skippedCount
              )
            },
            {
              name: 'Running',
              data: res.trend.map(
                x => x.runningCount
              )
            }
          ],

          xaxis: {
            categories: res.trend.map(
              x =>
                new Date(
                  x.executionDate
                ).toLocaleDateString()
            )
          }
        };

          this.results =
            res.results;

          this.executionLogs =
            res.logs;

          this.recentLogs =
            res.logs.slice(0, 5);

          this.lastUpdatedAt =
            new Date();

          this.updateLastUpdatedLabel();

          this.isLoading = false;
        },

        error: (error) => {

          console.error('Dashboard Load Error', error);

          this.isLoading = false;

          this.toaster.error(
            'Unable to load dashboard data.'
          );
        }
      });
  }

  get isPersonalizedView(): boolean {
    return this.authService.isTester();
  }

  get hasExecutionTrend(): boolean {
    return this.executionTrend.length > 0;
  }

  // --- Export ---
  // Exports whichever table is actually on screen - myTestCases for the personalized
  // Tester view, the full testCases otherwise - so what gets exported always matches
  // what's visible, not a different/hidden dataset.
  private get exportRows() {
    return this.results;
  }

  private get exportFileNamePrefix(): string {

    const releaseName =
      this.summary?.releaseName ??
      'release';

    const safeName =
      releaseName.replace(
        /[^a-z0-9]+/gi,
        '_'
      );

    return `${safeName}_results`;
  }

  private buildCsvValue(value: string | number | undefined | null): string {
    const text = (value ?? '').toString();
    // Quote any field containing a comma, quote, or newline - and escape embedded
    // quotes by doubling them - the standard CSV escaping rules (RFC 4180), needed
    // since test descriptions/error messages can freely contain any of these.
    if (/[",\n]/.test(text)) {
      return `"${text.replace(/"/g, '""')}"`;
    }
    return text;
  }

  onExportCsv(): void {
    if (!this.selectedRelease) return;

    const rows = this.exportRows;
    if (rows.length === 0) {
      this.toaster.info('There is nothing to export for the current view.');
      return;
    }

    const headers = [
      'Test Case ID',
      'Test Case Name',
      'Description',
      'Environment',
      'Priority',
      'Status',
      'Duration (s)',
      'Assigned To',
    ];

    const lines = [headers.map((h) => this.buildCsvValue(h)).join(',')];
    for (const tc of rows) {
      lines.push(
        [
          tc.testCaseId,
          tc.testCaseName,
          tc.testCaseDescription,
          tc.environmentName,
          tc.priority,
          tc.assignmentStatus,
          tc.durationSeconds != null ? tc.durationSeconds.toFixed(2) : '',
          tc.assignedUserName,
        ]
          .map((v) => this.buildCsvValue(v))
          .join(',')
      );
    }

    // Prepending a UTF-8 BOM so Excel (the most common consumer of a "CSV export"
    // button) doesn't mis-render special characters in test names/descriptions.
    const blob = new Blob(['\uFEFF' + lines.join('\r\n')], {
      type: 'text/csv;charset=utf-8;',
    });
    this.downloadBlob(blob, `${this.exportFileNamePrefix}.csv`);
    this.toaster.success('CSV exported.');
  }

  onExportPdf(): void {
    if (!this.selectedRelease) return;

    const rows = this.exportRows;
    if (rows.length === 0) {
      this.toaster.info('There is nothing to export for the current view.');
      return;
    }

    const doc = new jsPDF({ orientation: 'landscape' });

    doc.setFontSize(14);
    doc.text(
      `${this.summary?.releaseName ?? ''} v${this.summary?.releaseVersion ?? ''} - Test Case Results`,
      14,
      15
    );

    doc.setFontSize(10);
    const total =
      this.summary?.totalTests ?? 0;

    const passed =
      this.summary?.passedTests ?? 0;

    const failed =
      this.summary?.failedTests ?? 0;

    const runningSkipped =
      this.summary?.runningSkippedTests ?? 0;

    doc.text(
      `Total: ${total}   Passed: ${passed}   Failed: ${failed}   Running/Skipped: ${runningSkipped}   Exported: ${new Date().toLocaleString()}`,
      14,
      22
    );

    autoTable(doc, {
      startY: 28,
      head: [
        [
          'Test Case ID',
          'Test Case Name',
          'Description',
          'Environment',
          'Priority',
          'Status',
          'Duration (s)',
          'Assigned To',
        ],
      ],
      body: rows.map((tc) => [
        tc.testCaseId,
        tc.testCaseName,
        tc.testCaseDescription,
        tc.environmentName,
        tc.priority,
        tc.assignmentStatus,
        tc.durationSeconds != null ? tc.durationSeconds.toFixed(2) : '',
        tc.assignedUserName,
      ]),
      styles: { fontSize: 8 },
      headStyles: { fillColor: [108, 52, 131] }, // matches the app's purple branding
    });

    doc.save(`${this.exportFileNamePrefix}.pdf`);
    this.toaster.success('PDF exported.');
  }

  private downloadBlob(blob: Blob, fileName: string): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  onRefreshClick(): void {

    if (!this.selectedRelease) {
      return;
    }

    this.loadDashboard(
      this.selectedRelease.releaseId
    );
  }

  private updateLastUpdatedLabel(): void {
    if (!this.lastUpdatedAt) {
      this.lastUpdatedLabel = '—';
      return;
    }

    const seconds = Math.floor(
      (Date.now() - this.lastUpdatedAt.getTime()) / 1000
    );

    if (seconds < 10) {
      this.lastUpdatedLabel = 'just now';
    } else if (seconds < 60) {
      this.lastUpdatedLabel = `${seconds}s ago`;
    } else if (seconds < 3600) {
      this.lastUpdatedLabel = `${Math.floor(seconds / 60)}m ago`;
    } else {
      this.lastUpdatedLabel = `${Math.floor(seconds / 3600)}h ago`;
    }
  }

  // Same convention as release-management.component.ts's statusPillClass /
  // test-case-execution-panel.component.ts's releaseLifecycleBadgeClass, so the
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

  onViewScreenshots(testCase: any) {
    this.screenshotService
      .getScreenshotsByAssignmentTestCaseIdAsync(testCase.testCaseAssignmentId)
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

  getBadgeClass(status?: string): string {
    switch (status) {
      case 'Assigned':
        return 'bg-primary text-white';

      case 'Queued':
        return 'bg-light text-dark border';

      case 'Scheduled':
        return 'bg-info text-dark';

      case 'InProgress':
        return 'bg-warning text-dark';

      case 'Passed':
        return 'bg-success text-white';

      case 'Failed':
        return 'bg-danger text-white';

      case 'Cancelled':
        return 'bg-dark text-white';

      case 'Unassigned':
        return 'bg-secondary text-white';

      default:
        return 'bg-light text-dark border';
    }
  }
  ngOnDestroy(): void {
    if (this.tickTimer) clearInterval(this.tickTimer);
  }

  get hasExecutionData(): boolean {
    return (
      (this.executionOverview?.passedTests ?? 0) +
      (this.executionOverview?.failedTests ?? 0) +
      (this.executionOverview?.skippedTests ?? 0) +
      (this.executionOverview?.runningTests ?? 0) +
      (this.executionOverview?.notStartedTests ?? 0)
    ) > 0;
  }

  onViewLogs(
    row: IDashboardResult
  ): void {

    const logs =
      this.executionLogs.filter(
        log =>
          log.executionId ===
          row.executionId
      );

    if (logs.length === 0) {
      this.toaster.info(
        'No execution logs are available for this test case.'
      );

      return;
    }

    this.executionLogsDialog.open(
      logs
    );
  }

  openFullLogsModal(): void {

    if (this.executionLogs.length === 0) {
      this.toaster.info(
        'No execution logs are available for the selected release.'
      );

      return;
    }

    this.executionLogsDialog.open(
      this.executionLogs
    );
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Test Case Execution Summary');
  }
}
