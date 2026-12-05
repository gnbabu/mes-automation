import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import { BreadcrumbComponent } from
  'app/core/components/breadcrumb/breadcrumb.component';

import { AppDropdownComponent } from
  'app/core/components/app-dropdown/app-dropdown.component';

import {
  IEnvironmentModel,
  IReleaseRequestDto,
  ITestCaseModel,
  ITestSuiteModel,
  ITestCaseTypeModel,
  INavigation
} from '@interfaces';

import {
  AuthService,
  CommonToasterService,
  ReleaseManagementService,
  NavigationService
} from '@services';

@Component({
  standalone: true,
  selector: 'app-release-form',
  imports: [
    CommonModule,
    FormsModule,
    BreadcrumbComponent,
    AppDropdownComponent
  ],
  templateUrl: './release-form.component.html',
  styleUrl: './release-form.component.css'
})
export class ReleaseFormComponent
  implements OnInit {

  model: IReleaseRequestDto = {
    releaseName: '',
    version: '',
    environmentId: undefined,
    description: '',
    testSuiteIds: [],
    testCaseIds: [],
    headerColorStart: '#5c3c9e',
    headerColorEnd: '#7c4dff'
  };

  permission?: INavigation;

  statusOptions: ITestCaseTypeModel[] = [];

  statusTextAccessor =
    (x: ITestCaseTypeModel) =>
      x.testCaseTypeName;

  selectedStatusFilter = 'All';

  allEnvironments: IEnvironmentModel[] = [];

  availableTestSuites: ITestSuiteModel[] = [];

  availableTestCases: ITestCaseModel[] = [];

  selectedTestSuites: ITestSuiteModel[] = [];

  selectedTestCases: ITestCaseModel[] = [];

  testSuiteSearch = '';

  testCaseSearch = '';

  isEdit = false;

  isSaving = false;

  validationErrors: string[] = [];

  apiError = '';

  saveAttempted = false;

  releaseId!: number;

  headerColorStart?: string;
  headerColorEnd?: string;

  existingLifecycle = '';

  environmentOptionLabel =
    (e: IEnvironmentModel) =>
      e.environmentName;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private releaseManagementService:
      ReleaseManagementService,
    private authService:
      AuthService,
    private toaster:
      CommonToasterService,
    private navigationService:
      NavigationService
  ) { }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'RELEASE_MANAGEMENT'
      );

    const id =
      this.route.snapshot
        .paramMap
        .get('id');

    this.isEdit = !!id;

    const hasPermission =
      this.isEdit
        ? this.permission?.canEdit
        : this.permission?.canCreate;

    if (!hasPermission) {

      this.toaster.error(
        'You do not have permission to access this page.'
      );

      this.router.navigate([
        '/release-management'
      ]);

      return;
    }

    if (id) {

      this.releaseId =
        Number(id);
    }

    this.loadEnvironments();

    this.loadTestSuites();

    this.loadStatuses();

    if (this.isEdit) {
      this.loadRelease();
    }
  }

  private loadEnvironments(): void {

    this.releaseManagementService
      .getEnvironments()
      .subscribe({
        next: response => {

          this.allEnvironments =
            response || [];
        },

        error: () => {

          this.toaster.error(
            'Unable to load environments.'
          );
        }
      });
  }

  clearSelections(): void {

    if (!this.canModifyRelease) {
      return;
    }

    this.selectedTestSuites = [];
    this.selectedTestCases = [];
    this.model.testSuiteIds = [];
    this.model.testCaseIds = [];
    this.availableTestCases = [];
  }

  private loadTestSuites(): void {

    this.releaseManagementService
      .getTestSuites()
      .subscribe({
        next: response => {

          this.availableTestSuites =
            response || [];
        },

        error: () => {

          this.toaster.error(
            'Unable to load test suites.');
        }
      });
  }

  private loadStatuses(): void {
    this.releaseManagementService
      .getTestCaseTypes()
      .subscribe({
        next: response => {

          this.statusOptions = [
            {
              testCaseTypeId: 0,
              testCaseTypeName: 'All'
            },
            ...(response || [])
          ];
        },
        error: () => {

          this.toaster.error(
            'Unable to load test case types.'
          );
        }
      });
  }

  private loadRelease(): void {

    this.releaseManagementService
      .getById(
        this.releaseId
      )
      .subscribe({
        next: release => {

          this.model = {
            releaseId: release.releaseId,
            releaseName: release.releaseName,
            version: release.version,
            environmentId: release.environmentId,
            description: release.description,
            testSuiteIds: [],
            testCaseIds: [],
            headerColorStart: release.headerColorStart ?? '#5c3c9e',
            headerColorEnd: release.headerColorEnd ?? '#7c4dff'
          };

          this.existingLifecycle =
            release.releaseLifecycle || '';

          this.loadReleaseSelections();
        },

        error: () => {

          this.toaster.error(
            'Release not found.');

          this.router.navigate([
            '/release-management'
          ]);
        }
      });
  }

  isTestSuiteSelected(
    testSuiteId: number
  ): boolean {
    return this.selectedTestSuites.some(
      x => x.testSuiteId === testSuiteId
    );
  }

  isTestCaseSelected(
    testCaseId: number
  ): boolean {

    return this.selectedTestCases.some(
      x => x.testCaseId === testCaseId
    );
  }

  getStatusClass(status: string): string {

    switch (status?.toLowerCase()) {

      case 'pending':
        return 'status-pending';

      case 'approved':
        return 'status-approved';

      case 'extracting':
        return 'status-extracting';

      case 'extracted':
        return 'status-extracted';

      case 'validating':
        return 'status-validating';

      case 'activating':
        return 'status-activating';

      case 'activated':
        return 'status-activated';

      case 'rejected':
        return 'status-rejected';

      case 'extraction failed':
      case 'validation failed':
      case 'activation failed':
      case 'processing failed':
        return 'status-failed';

      default:
        return 'status-default';
    }
  }


  private loadReleaseSelections(): void {

    this.releaseManagementService
      .getReleaseTestSuites(
        this.releaseId
      )
      .subscribe({
        next: suites => {

          this.selectedTestSuites =
            suites || [];

          this.model.testSuiteIds =
            this.selectedTestSuites.map(
              suite => suite.testSuiteId
            );

          this.selectedTestSuites.forEach(
            suite =>
              this.loadTestCases(
                suite.testSuiteId
              )
          );
        },

        error: () => {

          this.toaster.error(
            'Unable to load the release Test Suites.'
          );
        }
      });

    this.releaseManagementService
      .getReleaseTestCases(
        this.releaseId
      )
      .subscribe({
        next: testCases => {

          this.selectedTestCases =
            testCases || [];

          this.model.testCaseIds =
            this.selectedTestCases.map(
              testCase =>
                testCase.testCaseId
            );
        },

        error: () => {

          this.toaster.error(
            'Unable to load the release Test Cases.'
          );
        }
      });
  }

  get releaseTestCases():
    ITestCaseModel[] {

    const selectedSuiteIds =
      new Set(
        this.selectedTestSuites.map(
          suite => suite.testSuiteId
        )
      );

    const testCaseMap =
      new Map<number, ITestCaseModel>();

    this.availableTestCases
      .filter(
        testCase =>
          selectedSuiteIds.has(
            testCase.testSuiteId
          )
      )
      .forEach(
        testCase =>
          testCaseMap.set(
            testCase.testCaseId,
            testCase
          )
      );

    this.selectedTestCases.forEach(
      testCase =>
        testCaseMap.set(
          testCase.testCaseId,
          testCase
        )
    );

    return Array.from(
      testCaseMap.values()
    );
  }

  get estimatedExecutionTime(): string {

    const totalSeconds =
      this.releaseTestCases.reduce(
        (sum, testCase) =>
          sum +
          (
            testCase
              .estimatedDurationSeconds || 0
          ),
        0
      );

    const hours =
      Math.floor(
        totalSeconds / 3600
      );

    const minutes =
      Math.floor(
        (totalSeconds % 3600) / 60
      );

    if (hours > 0) {
      return `${hours}h ${minutes}m`;
    }

    return `${minutes}m`;
  }

  loadTestCases(
    testSuiteId: number
  ): void {

    this.releaseManagementService
      .getTestCasesByTestSuite(
        testSuiteId
      )
      .subscribe({
        next: response => {

          const newTestCases = response || [];

          this.availableTestCases = [
            ...this.availableTestCases,
            ...newTestCases.filter(
              tc =>
                !this.availableTestCases.some(
                  existing =>
                    existing.testCaseId === tc.testCaseId
                )
            )
          ];

        },

        error: () => {

          this.toaster.error(
            'Unable to load test cases.');
        }
      });
  }

  selectAllTestSuites(): void {

    if (!this.canModifyRelease) {
      return;
    }

    const allSelected =
      this.availableTestSuites.length > 0 &&
      this.availableTestSuites.every(
        suite =>
          this.isTestSuiteSelected(
            suite.testSuiteId
          )
      );

    if (allSelected) {

      this.availableTestSuites.forEach(
        suite =>
          this.removeTestSuite(
            suite.testSuiteId
          )
      );

      return;
    }

    this.availableTestSuites.forEach(
      suite => {

        if (!this.isTestSuiteSelected(
          suite.testSuiteId
        )) {

          this.addTestSuite(
            suite
          );
        }
      }
    );
  }

  selectAllTestCases(): void {

    if (!this.canModifyRelease) {
      return;
    }

    const allSelected =
      this.availableTestCases.length > 0 &&
      this.availableTestCases.every(
        testCase =>
          this.isTestCaseSelected(
            testCase.testCaseId
          )
      );

    if (allSelected) {

      this.availableTestCases.forEach(
        testCase =>
          this.removeTestCase(
            testCase.testCaseId
          )
      );

      return;
    }

    this.availableTestCases.forEach(
      testCase => {

        if (!this.isTestCaseSelected(
          testCase.testCaseId
        )) {

          this.addTestCase(
            testCase
          );
        }
      }
    );
  }

  get areAllTestSuitesSelected(): boolean {

    return this.availableTestSuites.length > 0 &&
      this.availableTestSuites.every(
        suite =>
          this.isTestSuiteSelected(
            suite.testSuiteId
          )
      );
  }

  get areAllTestCasesSelected(): boolean {

    return this.availableTestCases.length > 0 &&
      this.availableTestCases.every(
        testCase =>
          this.isTestCaseSelected(
            testCase.testCaseId
          )
      );
  }

  addTestSuite(
    testSuite: ITestSuiteModel
  ): void {

    if (!this.canModifyRelease) {
      return;
    }

    const exists =
      this.selectedTestSuites.some(
        x =>
          x.testSuiteId ===
          testSuite.testSuiteId
      );

    if (exists) {
      return;
    }

    this.selectedTestSuites.push(
      testSuite
    );

    this.model.testSuiteIds?.push(
      testSuite.testSuiteId
    );

    this.loadTestCases(
      testSuite.testSuiteId
    );
  }

  toggleTestSuite(
    testSuite: ITestSuiteModel
  ): void {

    if (!this.canModifyRelease) {
      return;
    }

    const selected =
      this.isTestSuiteSelected(
        testSuite.testSuiteId
      );

    if (selected) {

      this.removeTestSuite(
        testSuite.testSuiteId
      );

      return;
    }

    this.addTestSuite(
      testSuite
    );
  }

  removeTestSuite(
    testSuiteId: number
  ): void {

    if (!this.canModifyRelease) {
      return;
    }

    this.selectedTestSuites =
      this.selectedTestSuites.filter(
        x =>
          x.testSuiteId !==
          testSuiteId
      );

    this.selectedTestCases =
      this.selectedTestCases.filter(
        x =>
          x.testSuiteId !==
          testSuiteId
      );

    this.model.testSuiteIds =
      this.model.testSuiteIds?.filter(
        x => x !== testSuiteId
      );

    this.model.testCaseIds =
      this.selectedTestCases.map(
        x => x.testCaseId
      );

    // Clear displayed test cases
    this.availableTestCases =
      this.availableTestCases.filter(
        x => x.testSuiteId !== testSuiteId
      );
  }

  toggleTestCase(
    testCase: ITestCaseModel
  ): void {

    if (!this.canModifyRelease) {
      return;
    }

    const selected =
      this.isTestCaseSelected(
        testCase.testCaseId
      );

    if (selected) {

      this.removeTestCase(
        testCase.testCaseId
      );

      return;
    }

    this.addTestCase(
      testCase
    );
  }

  addTestCase(
    testCase: ITestCaseModel
  ): void {

    if (!this.canModifyRelease) {
      return;
    }

    const exists =
      this.selectedTestCases.some(
        x =>
          x.testCaseId ===
          testCase.testCaseId
      );

    if (exists) {
      return;
    }

    this.selectedTestCases.push(
      testCase
    );

    this.model.testCaseIds?.push(
      testCase.testCaseId
    );

  }


  removeTestCase(
    testCaseId: number
  ): void {

    if (!this.canModifyRelease) {
      return;
    }

    this.selectedTestCases =
      this.selectedTestCases.filter(
        x =>
          x.testCaseId !== testCaseId
      );

    this.model.testCaseIds =
      this.model.testCaseIds?.filter(
        x => x !== testCaseId
      );
  }

  get filteredTestSuites():
    ITestSuiteModel[] {

    const search =
      this.testSuiteSearch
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
          .includes(search) ||
        suite.status
          ?.toLowerCase()
          .includes(search)
    );
  }

  get filteredTestCases():
    ITestCaseModel[] {

    const search =
      this.testCaseSearch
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

        const matchesType =
          !this.selectedStatusFilter ||
          this.selectedStatusFilter === 'All' ||
          testCase.testCaseTypeName ===
          this.selectedStatusFilter;

        return matchesSearch && matchesType;
      }
    );
  }

  get selectedTestSuiteCount(): number {

    return this.selectedTestSuites.length;
  }

  get selectedTestCaseCount(): number {

    return this.selectedTestCases.length;
  }

  get totalSelectedTestCases(): number {

    const suiteTestCaseCount =
      this.selectedTestSuites.reduce(
        (total, suite) =>
          total +
          (suite.testCaseCount || 0),
        0
      );

    const selectedSuiteIds =
      new Set(
        this.selectedTestSuites.map(
          suite => suite.testSuiteId
        )
      );

    const individualTestCaseCount =
      this.selectedTestCases.filter(
        testCase =>
          !selectedSuiteIds.has(
            testCase.testSuiteId
          )
      ).length;

    return suiteTestCaseCount +
      individualTestCaseCount;
  }

  get selectableEnvironments():
    IEnvironmentModel[] {

    return this.allEnvironments.filter(
      x =>
        x.isActive ||
        x.environmentId ===
        this.model.environmentId
    );
  }

  get canEditIdentity(): boolean {

    return !this.isEdit ||
      (
        this.existingLifecycle || ''
      ).toLowerCase() ===
      'draft';
  }

  private validateRelease(): boolean {

    this.validationErrors = [];
    this.apiError = '';

    const releaseName =
      this.model.releaseName?.trim();

    const version =
      this.model.version?.trim();

    const description =
      this.model.description?.trim();

    const headerColorStart =
      this.model.headerColorStart?.trim();

    const headerColorEnd =
      this.model.headerColorEnd?.trim();

    if (!releaseName) {
      this.validationErrors.push(
        'Release Name is required.'
      );
    } else if (releaseName.length > 100) {
      this.validationErrors.push(
        'Release Name cannot exceed 100 characters.'
      );
    }

    if (!version) {
      this.validationErrors.push(
        'Version is required.'
      );
    } else if (version.length > 50) {
      this.validationErrors.push(
        'Version cannot exceed 50 characters.'
      );
    }

    if (
      this.model.environmentId === undefined ||
      this.model.environmentId === null ||
      this.model.environmentId <= 0
    ) {
      this.validationErrors.push(
        'Environment is required.'
      );
    }

    if (
      description &&
      description.length > 255
    ) {
      this.validationErrors.push(
        'Description cannot exceed 255 characters.'
      );
    }

    if (
      !this.isValidHexColor(
        headerColorStart
      )
    ) {
      this.validationErrors.push(
        'Start Color must use a valid hex color, such as #5c3c9e.'
      );
    }

    if (
      !this.isValidHexColor(
        headerColorEnd
      )
    ) {
      this.validationErrors.push(
        'End Color must use a valid hex color, such as #7c4dff.'
      );
    }

    const hasTestSuites =
      (this.model.testSuiteIds?.length ?? 0) > 0;

    const hasTestCases =
      (this.model.testCaseIds?.length ?? 0) > 0;

    if (
      !hasTestSuites &&
      !hasTestCases
    ) {
      this.validationErrors.push(
        'Select at least one Test Suite or individual Test Case.'
      );
    }

    return this.validationErrors.length === 0;
  }

  private isValidHexColor(
    value?: string
  ): boolean {

    if (!value) {
      return false;
    }

    return /^#[0-9A-Fa-f]{6}$/.test(
      value
    );
  }

  private handleSaveError(
    error: any,
    fallbackMessage: string
  ): void {

    const serverMessage =
      this.extractApiErrorMessage(
        error
      );

    this.apiError =
      serverMessage ||
      fallbackMessage;

    this.toaster.error(
      this.apiError
    );

    this.scrollToValidationSummary();
  }

  private extractApiErrorMessage(
    error: any
  ): string {

    if (
      typeof error?.error === 'string' &&
      error.error.trim()
    ) {
      return error.error;
    }

    if (
      typeof error?.error?.message ===
      'string'
    ) {
      return error.error.message;
    }

    if (
      typeof error?.error?.title ===
      'string'
    ) {
      return error.error.title;
    }

    const validationErrors =
      error?.error?.errors;

    if (validationErrors) {

      const messages =
        Object.values(validationErrors)
          .flat()
          .filter(
            message =>
              typeof message === 'string'
          );

      if (messages.length > 0) {
        return messages.join(' ');
      }
    }

    switch (error?.status) {

      case 0:
        return 'Unable to connect to the server. Check your connection and try again.';

      case 400:
        return 'The release information is invalid. Review the entered values and try again.';

      case 401:
        return 'Your session has expired. Sign in again and retry the operation.';

      case 403:
        return 'You do not have permission to manage releases.';

      case 404:
        return 'The release or a selected item could not be found.';

      case 409:
        return 'A release with the same name and version already exists.';

      case 500:
        return 'The server could not save the release. Review the application logs for details.';

      default:
        return '';
    }
  }

  private scrollToValidationSummary(): void {

    setTimeout(() => {

      document
        .getElementById(
          'release-validation-summary'
        )
        ?.scrollIntoView({
          behavior: 'smooth',
          block: 'center'
        });

    });
  }

  get canModifyRelease(): boolean {

    return this.isEdit
      ? !!this.permission?.canEdit
      : !!this.permission?.canCreate;
  }

  save(): void {

    const hasPermission =
      this.isEdit
        ? this.permission?.canEdit
        : this.permission?.canCreate;

    if (!hasPermission) {
      return;
    }

    this.saveAttempted = true;
    this.apiError = '';

    if (!this.validateRelease()) {

      this.toaster.error(
        'Please correct the highlighted errors.'
      );

      this.scrollToValidationSummary();

      return;
    }

    this.isSaving = true;

    const user =
      this.authService
        .getLoggedInUser();

    if (this.isEdit) {

      this.model.modifiedBy =
        user?.userId;

      this.releaseManagementService
        .update(
          this.releaseId,
          this.model
        )
        .subscribe({
          next: () => {

            this.toaster.success(
              'Release updated successfully.'
            );

            this.router.navigate([
              '/release-management'
            ]);
          },

          error: error => {

            this.isSaving = false;

            console.error(
              'Create Release failed:',
              error
            );

            console.error(
              'Status:',
              error?.status
            );

            console.error(
              'Response:',
              error?.error
            );

            console.error(
              'Validation errors:',
              error?.error?.errors
            );

            this.handleSaveError(
              error,
              'Unable to create the release.'
            );
          }
        });

      return;
    }

    this.model.createdBy =
      user?.userId;

    this.releaseManagementService
      .create(
        this.model
      )
      .subscribe({
        next: () => {

          this.toaster.success(
            'Release created successfully.'
          );

          this.router.navigate([
            '/release-management'
          ]);
        },

        error: error => {

          this.isSaving = false;

          console.error(
            'Create Release failed:',
            error
          );

          console.error(
            'Status:',
            error?.status
          );

          console.error(
            'Response:',
            error?.error
          );

          console.error(
            'Validation errors:',
            error?.error?.errors
          );

          this.handleSaveError(
            error,
            'Unable to create the release.'
          );
        }
      });
  }

  cancel(): void {
    this.router.navigate(
      ['/release-management']
    );
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Test Case Execution Panel');
  }
}