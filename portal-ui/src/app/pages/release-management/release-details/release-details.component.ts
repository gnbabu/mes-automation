import { CommonModule } from '@angular/common';
import {
  Component,
  OnDestroy,
  OnInit
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  ActivatedRoute,
  Router,
  RouterModule
} from '@angular/router';
import { forkJoin } from 'rxjs';

import {
  IReleaseModel,
  ITestCaseModel,
  ITestSuiteModel,
  IReleaseDetailsSummary,
  ILatestReleaseExecution,
  INavigation
} from '@interfaces';

import {
  AuthService,
  CommonToasterService,
  ReleaseManagementService,
  NavigationService
} from '@services';

import { BreadcrumbComponent } from
  'app/core/components/breadcrumb/breadcrumb.component';



type IncludedTestTab =
  | 'test-suites'
  | 'individual-tests';

@Component({
  selector: 'app-release-details',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    BreadcrumbComponent
  ],
  templateUrl: './release-details.component.html',
  styleUrl: './release-details.component.css'
})
export class ReleaseDetailsComponent
  implements OnInit, OnDestroy {

  releaseId = 0;
  permission?: INavigation;

  release: IReleaseModel | null = null;

  releaseTestSuites: ITestSuiteModel[] = [];
  releaseTestCases: ITestCaseModel[] = [];

  releaseSummary: IReleaseDetailsSummary | null = null;
  latestExecution: ILatestReleaseExecution | null = null;

  activeTab: IncludedTestTab = 'test-suites';

  testSuiteSearch = '';
  testCaseSearch = '';

  loading = false;
  runningRelease = false;
  updatingStatus = false;
  deletingRelease = false;
  activatingRelease = false;

  lastUpdated: Date | null = null;

  private refreshInterval: ReturnType<
    typeof setInterval
  > | null = null;

  private readonly refreshSeconds = 10;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private releaseManagementService: ReleaseManagementService,
    private authService: AuthService,
    private toaster: CommonToasterService,
    private navigationService: NavigationService
  ) { }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'RELEASE_MANAGEMENT'
      );

    if (!this.permission?.canView) {

      this.toaster.error(
        'You do not have permission to access this page.'
      );

      this.router.navigate([
        '/release-management'
      ]);

      return;
    }

    this.releaseId = Number(
      this.route.snapshot.paramMap.get('id')
    );

    if (!this.releaseId) {
      this.toaster.error(
        'A valid release ID is required.'
      );

      this.back();
      return;
    }

    this.loadReleaseDetails();
    this.startAutoRefresh();
  }

  ngOnDestroy(): void {
    this.stopAutoRefresh();
  }

  activateRelease(): void {

    if (!this.permission?.canApprove) {
      return;
    }

    if (
      !this.release ||
      this.isActivated ||
      this.activatingRelease
    ) {
      return;
    }

    const confirmed = confirm(
      `Activate release "${this.release.releaseName}" (${this.release.version || 'No Version'})?`
    );

    if (!confirmed) {
      return;
    }

    const user = this.authService.getLoggedInUser();

    if (!user?.userId) {
      this.toaster.error(
        'Unable to identify the logged-in user.'
      );
      return;
    }

    this.activatingRelease = true;

    this.releaseManagementService
      .activateRelease(
        this.releaseId,
        user.userId
      )
      .subscribe({
        next: () => {
          this.activatingRelease = false;

          this.toaster.success(
            'Release activated successfully.'
          );

          this.loadReleaseDetails(true);
        },

        error: () => {
          this.activatingRelease = false;

          this.toaster.error(
            'Unable to activate the release.'
          );
        }
      });
  }

  /*
   * INITIAL PAGE LOAD
   */
  loadReleaseDetails(
    silent = false
  ): void {

    if (!silent) {
      this.loading = true;
    }

    forkJoin({
      release:
        this.releaseManagementService
          .getById(this.releaseId),

      testSuites:
        this.releaseManagementService
          .getReleaseTestSuites(this.releaseId),

      testCases:
        this.releaseManagementService
          .getReleaseTestCases(this.releaseId),

      summary:
        this.releaseManagementService
          .getReleaseSummary(this.releaseId)
    })
      .subscribe({
        next: result => {
          this.release =
            result.release;

          this.releaseTestSuites =
            result.testSuites || [];

          this.releaseTestCases =
            result.testCases || [];

          this.releaseSummary =
            (result.summary ||
              null) as IReleaseDetailsSummary | null;

          this.latestExecution =
            this.releaseSummary?.latestExecution ||
            null;

          this.lastUpdated =
            new Date();

          this.loading = false;
        },

        error: () => {
          this.loading = false;

          if (!silent) {
            this.release = null;

            this.toaster.error(
              'Unable to load release details.'
            );
          }
        }
      });
  }

  /*
   * AUTO REFRESH
   */
  private startAutoRefresh(): void {
    this.stopAutoRefresh();

    this.refreshInterval =
      setInterval(() => {
        if (this.isUserPerformingAction) {
          return;
        }

        this.refreshPageData();
      }, this.refreshSeconds * 1000);
  }

  private stopAutoRefresh(): void {
    if (!this.refreshInterval) {
      return;
    }

    clearInterval(this.refreshInterval);
    this.refreshInterval = null;
  }

  private refreshPageData(): void {
    forkJoin({
      release:
        this.releaseManagementService
          .getById(this.releaseId),

      summary:
        this.releaseManagementService
          .getReleaseSummary(this.releaseId)
    })
      .subscribe({
        next: result => {
          this.release =
            result.release;

          this.releaseSummary =
            (result.summary ||
              null) as IReleaseDetailsSummary | null;

          this.latestExecution =
            this.releaseSummary?.latestExecution ||
            null;

          this.lastUpdated =
            new Date();
        }
      });
  }

  /*
   * HEADER ACTIONS
   */
  back(): void {
    this.router.navigate([
      '/release-management'
    ]);
  }

  editRelease(): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.router.navigate([
      '/release-management/edit',
      this.releaseId
    ]);
  }

  runRelease(): void {

    if (!this.permission?.canExecute) {
      return;
    }

    if (!this.release) {
      return;
    }

    if (!this.release.isActive) {
      this.toaster.error(
        'The release must be enabled before it can be run.'
      );

      return;
    }

    if (this.uniqueTestCount === 0) {
      this.toaster.error(
        'The release does not contain any tests.'
      );

      return;
    }

    /*
     * The current ReleaseManagementService does not contain
     * a run-release endpoint. Route to the existing execution
     * page and pass the release ID.
     */
    this.router.navigate(
      ['/test-case-execution'],
      {
        queryParams: {
          releaseId: this.releaseId
        }
      }
    );
  }

  toggleStatus(): void {

    if (!this.permission?.canEdit) {
      return;
    }

    if (
      !this.release ||
      this.updatingStatus
    ) {
      return;
    }

    const user =
      this.authService.getLoggedInUser();

    if (!user?.userId) {
      this.toaster.error(
        'Unable to identify the logged-in user.'
      );

      return;
    }

    const currentlyActive =
      this.release.isActive;

    const newStatus =
      !currentlyActive;

    this.updatingStatus = true;

    this.releaseManagementService
      .toggleStatus(
        this.releaseId,
        newStatus,
        user.userId
      )
      .subscribe({
        next: () => {
          this.updatingStatus = false;

          if (this.release) {
            this.release.isActive =
              newStatus;
          }

          this.toaster.success(
            currentlyActive
              ? 'Release disabled successfully.'
              : 'Release enabled successfully.'
          );

          this.refreshPageData();
        },

        error: () => {
          this.updatingStatus = false;

          this.toaster.error(
            'Unable to update the release status.'
          );
        }
      });
  }

  deleteRelease(): void {
    
    if (!this.permission?.canDelete) {
      return;
    }

    if (
      !this.release ||
      this.deletingRelease
    ) {
      return;
    }

    const confirmed =
      confirm(
        `Permanently delete release ` +
        `"${this.release.releaseName}" ` +
        `(${this.release.version})?`
      );

    if (!confirmed) {
      return;
    }

    const user =
      this.authService.getLoggedInUser();

    if (!user?.userId) {
      this.toaster.error(
        'Unable to identify the logged-in user.'
      );

      return;
    }

    this.deletingRelease = true;

    this.releaseManagementService
      .deleteRelease(
        this.releaseId,
        user.userId
      )
      .subscribe({
        next: () => {
          this.deletingRelease = false;

          this.toaster.success(
            'Release deleted successfully.'
          );

          this.router.navigate([
            '/release-management'
          ]);
        },

        error: () => {
          this.deletingRelease = false;

          this.toaster.error(
            'Unable to delete the release.'
          );
        }
      });
  }

  /*
   * INCLUDED TEST TABS
   */
  selectTab(
    tab: IncludedTestTab
  ): void {

    this.activeTab = tab;
  }

  get filteredTestSuites():
    ITestSuiteModel[] {

    const term =
      this.testSuiteSearch
        .trim()
        .toLowerCase();

    if (!term) {
      return this.releaseTestSuites;
    }

    return this.releaseTestSuites
      .filter(testSuite => {
        const name =
          this.getTestSuiteName(testSuite)
            .toLowerCase();

        const version =
          this.getTestSuiteVersion(testSuite)
            .toLowerCase();

        return (
          name.includes(term) ||
          version.includes(term)
        );
      });
  }

  get filteredTestCases():
    ITestCaseModel[] {

    const term =
      this.testCaseSearch
        .trim()
        .toLowerCase();

    if (!term) {
      return this.releaseTestCases;
    }

    return this.releaseTestCases
      .filter(testCase => {
        const name =
          this.getTestCaseName(testCase)
            .toLowerCase();

        const testSuiteName =
          this.getTestCaseSuiteName(testCase)
            .toLowerCase();

        return (
          name.includes(term) ||
          testSuiteName.includes(term)
        );
      });
  }

  clearSearch(): void {
    if (
      this.activeTab === 'test-suites'
    ) {
      this.testSuiteSearch = '';
      return;
    }

    this.testCaseSearch = '';
  }

  /*
   * INCLUDED TEST ACTIONS
   */
  viewTestSuite(
    testSuite: ITestSuiteModel
  ): void {

    const testSuiteId =
      this.getTestSuiteId(testSuite);

    if (!testSuiteId) {
      this.toaster.error(
        'Unable to identify the selected test suite.'
      );

      return;
    }

    this.router.navigate([
      '/test-suite-management',
      testSuiteId
    ]);
  }

  viewTestCase(
    testCase: ITestCaseModel
  ): void {

    const testCaseId =
      this.getTestCaseId(testCase);

    if (!testCaseId) {
      this.toaster.error(
        'Unable to identify the selected test case.'
      );

      return;
    }

    this.router.navigate([
      '/test-case-management',
      testCaseId
    ]);
  }

  viewExecutionHistory(): void {
    this.router.navigate(
      ['/release-execution-history'],
      {
        queryParams: {
          releaseId: this.releaseId
        }
      }
    );
  }

  /*
   * RELEASE COMPOSITION
   */
  get testSuiteCount(): number {
    return (
      this.releaseSummary?.testSuiteCount ??
      this.releaseTestSuites.length
    );
  }

  get individualTestCaseCount(): number {
    return (
      this.releaseSummary
        ?.individualTestCaseCount ??
      this.releaseTestCases.length
    );
  }

  get uniqueTestCount(): number {
    return (
      this.releaseSummary?.uniqueTestCount ??
      this.release?.totalDiscoveredTests ??
      0
    );
  }

  get estimatedExecutionMinutes(): number {
    return (
      this.releaseSummary
        ?.estimatedExecutionMinutes ??
      0
    );
  }

  /*
   * RELEASE STATE
   */
  get isEnabled(): boolean {
    return !!this.release?.isActive;
  }

  get statusText(): string {
    return this.isEnabled
      ? 'Enabled'
      : 'Disabled';
  }

  get disableButtonText(): string {
    if (this.updatingStatus) {
      return this.isEnabled
        ? 'Disabling...'
        : 'Enabling...';
    }

    return this.isEnabled
      ? 'Disable'
      : 'Enable';
  }

  get disableButtonIcon(): string {
    return this.isEnabled
      ? 'fa-ban'
      : 'fa-check-circle';
  }

  get canRunRelease(): boolean {
    return (
      this.isEnabled &&
      this.uniqueTestCount > 0 &&
      !this.runningRelease
    );
  }

  get isUserPerformingAction(): boolean {
    return (
      this.runningRelease ||
      this.activatingRelease ||
      this.updatingStatus ||
      this.deletingRelease
    );
  }

  /*
   * LATEST EXECUTION
   */
  get latestExecutionNumber():
    string {

    const execution =
      this.latestExecution;

    if (!execution) {
      return '—';
    }

    const number =
      execution.executionNumber ??
      execution.executionId;

    return number
      ? `#${number}`
      : '—';
  }

  get latestExecutionTotal(): number {
    return (
      this.latestExecution?.totalTests ??
      0
    );
  }

  get latestExecutionPassed(): number {
    return (
      this.latestExecution?.passedTests ??
      0
    );
  }

  get latestExecutionFailed(): number {
    return (
      this.latestExecution?.failedTests ??
      0
    );
  }

  get latestExecutionSkipped(): number {
    return (
      this.latestExecution?.skippedTests ??
      0
    );
  }

  get latestExecutionRunning(): number {
    return (
      this.latestExecution?.runningTests ??
      0
    );
  }

  get latestExecutionDuration(): string {
    if (!this.latestExecution) {
      return '—';
    }

    if (this.latestExecution.duration) {
      return this.latestExecution.duration;
    }

    const seconds =
      this.latestExecution.durationSeconds ??
      0;

    if (!seconds) {
      return '—';
    }

    const minutes =
      Math.floor(seconds / 60);

    const remainingSeconds =
      seconds % 60;

    return (
      `${minutes}m ` +
      `${remainingSeconds}s`
    );
  }

  get latestExecutionPassedPercent():
    number {

    return this.getExecutionPercent(
      this.latestExecutionPassed
    );
  }

  get latestExecutionFailedPercent():
    number {

    return this.getExecutionPercent(
      this.latestExecutionFailed
    );
  }

  get latestExecutionSkippedPercent():
    number {

    return this.getExecutionPercent(
      this.latestExecutionSkipped
    );
  }

  get latestExecutionRunningPercent():
    number {

    return this.getExecutionPercent(
      this.latestExecutionRunning
    );
  }

  private getExecutionPercent(
    value: number
  ): number {

    const total =
      this.latestExecutionTotal;

    if (!total) {
      return 0;
    }

    return Number(
      (
        (value / total) *
        100
      ).toFixed(2)
    );
  }

  /*
   * MODEL ACCESSORS
   *
   * These helpers tolerate minor naming differences between
   * test-suite and test-case interfaces while keeping the
   * HTML clean.
   */
  getTestSuiteId(
    testSuite: ITestSuiteModel
  ): number {

    const model =
      testSuite as unknown as
      Record<string, unknown>;

    return Number(
      model['testSuiteId'] ??
      0
    );
  }

  getTestSuiteName(
    testSuite: ITestSuiteModel
  ): string {

    const model =
      testSuite as unknown as
      Record<string, unknown>;

    return String(
      model['testSuiteName'] ??
      model['name'] ??
      'Unnamed Test Suite'
    );
  }

  getTestSuiteVersion(
    testSuite: ITestSuiteModel
  ): string {

    const model =
      testSuite as unknown as
      Record<string, unknown>;

    return String(
      model['version'] ??
      model['testSuiteVersion'] ??
      '—'
    );
  }

  getTestSuiteTestCaseCount(
    testSuite: ITestSuiteModel
  ): number {

    const model =
      testSuite as unknown as
      Record<string, unknown>;

    return Number(
      model['testCaseCount'] ??
      model['totalTestCases'] ??
      model['totalTests'] ??
      0
    );
  }

  getTestSuiteStatus(
    testSuite: ITestSuiteModel
  ): string {

    const model =
      testSuite as unknown as
      Record<string, unknown>;

    return String(
      model['status'] ??
      model['testSuiteStatus'] ??
      'Active'
    );
  }

  getTestCaseId(
    testCase: ITestCaseModel
  ): string {

    const model =
      testCase as unknown as
      Record<string, unknown>;

    return String(
      model['testCaseId'] ??
      ''
    );
  }

  getTestCaseName(
    testCase: ITestCaseModel
  ): string {

    const model =
      testCase as unknown as
      Record<string, unknown>;

    return String(
      model['testCaseName'] ??
      model['name'] ??
      'Unnamed Test Case'
    );
  }

  getTestCaseSuiteName(
    testCase: ITestCaseModel
  ): string {

    const model =
      testCase as unknown as
      Record<string, unknown>;

    return String(
      model['testSuiteName'] ??
      model['suiteName'] ??
      '—'
    );
  }

  get isDraft(): boolean {
    return (
      this.release?.releaseLifecycle || ''
    ).toLowerCase() === 'draft';
  }

  get isActivated(): boolean {
    return (
      this.release?.releaseLifecycle || ''
    ).toLowerCase() === 'active';
  }

  get canActivateRelease(): boolean {
    return (
      !!this.release &&
      !this.isActivated &&
      !this.activatingRelease
    );
  }

  get activateButtonText(): string {
    if (this.activatingRelease) {
      return 'Activating...';
    }

    if (this.isActivated) {
      return 'Activated';
    }

    return 'Activate Release';
  }

  getTestCaseStatus(
    testCase: ITestCaseModel
  ): string {

    const model =
      testCase as unknown as
      Record<string, unknown>;

    return String(
      model['status'] ??
      model['testCaseStatus'] ??
      'Active'
    );
  }

  /*
   * HELP
   */
  openEnvironmentHelp(): void {
    alert('Release Details');
  }

  get releaseLifecycleClass(): string {
    switch (this.release?.releaseLifecycle.toLowerCase()) {
      case 'draft':
        return 'lifecycle-draft';

      case 'active':
        return 'lifecycle-active';

      case 'completed':
        return 'lifecycle-completed';

      case 'rejected':
        return 'lifecycle-rejected';

      default:
        return '';
    }
  }
}