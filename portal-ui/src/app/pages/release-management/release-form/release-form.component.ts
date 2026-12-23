import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import { BreadcrumbComponent } from
  'app/core/components/breadcrumb/breadcrumb.component';

import { AppDropdownComponent } from
  'app/core/components/app-dropdown/app-dropdown.component';

import { forkJoin } from 'rxjs';

import {
  IEnvironmentModel,
  IReleaseRequestDto,
  ITestCaseModel,
  ITestSuiteModel,
  ITestCaseTypeModel,
  INavigation,
  IReleaseWorkflowDto,
  IReleaseWorkflowStepDto,
  IReleaseWorkflowNotificationDto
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

  releaseSelectionsLoading = false;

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

  workflowEnabled = false;

  workflowSteps: IReleaseWorkflowStepDto[] = [];

  workflowNotification: IReleaseWorkflowNotificationDto = {
    isEnabled: false,
    recipientEmails: [],
    includeTestResults: true,
    includeExecutionLogs: false,
    sendOnCompletion: true
  };

  newRecipientEmail = '';

  workflowStepEditorOpen = false;

  editingWorkflowStepIndex: number | null = null;

  workflowStepDraft: IReleaseWorkflowStepDto =
    this.createEmptyWorkflowStep();

  get workflowAvailableTestCases(): ITestCaseModel[] {

    const assignedToOtherSteps = new Set<number>();

    this.workflowSteps.forEach((step, index) => {

      if (index === this.editingWorkflowStepIndex) {
        return;
      }

      step.testCaseIds.forEach(id =>
        assignedToOtherSteps.add(id)
      );
    });

    return this.selectedTestCases.filter(
      tc => !assignedToOtherSteps.has(tc.testCaseId)
    );
  }

  private createEmptyWorkflowStep(): IReleaseWorkflowStepDto {
    return {
      stepOrder: 0,
      stepName: '',
      stepType: 'TestCase',
      testCaseIds: [],
      executionMode: 'Sequential',
      failureBehavior: 'Continue'
    };
  }

  setWorkflowEnabled(enabled: boolean): void {
    if (!this.canModifyRelease) {
      return;
    }

    this.workflowEnabled = enabled;
  }

  addWorkflowStep(): void {
    if (!this.canModifyRelease) {
      return;
    }

    this.editingWorkflowStepIndex = null;
    this.workflowStepDraft = this.createEmptyWorkflowStep();
    this.workflowStepEditorOpen = true;
  }

  editWorkflowStep(index: number): void {
    if (!this.canModifyRelease) {
      return;
    }

    this.editingWorkflowStepIndex = index;

    this.workflowStepDraft = {
      ...this.workflowSteps[index],
      testCaseIds: [...this.workflowSteps[index].testCaseIds]
    };

    this.workflowStepEditorOpen = true;
  }

  cancelWorkflowStep(): void {
    this.workflowStepEditorOpen = false;
    this.editingWorkflowStepIndex = null;
  }

  isWorkflowDraftTestCaseSelected(testCaseId: number): boolean {
    return this.workflowStepDraft.testCaseIds.includes(testCaseId);
  }

  toggleWorkflowDraftTestCase(testCaseId: number): void {

    const ids = this.workflowStepDraft.testCaseIds;

    if (this.workflowStepDraft.stepType === 'TestCase') {

      this.workflowStepDraft.testCaseIds =
        ids.includes(testCaseId)
          ? []
          : [testCaseId];

      return;
    }

    this.workflowStepDraft.testCaseIds =
      ids.includes(testCaseId)
        ? ids.filter(id => id !== testCaseId)
        : [...ids, testCaseId];
  }

  saveWorkflowStep(): void {
    const draft = this.workflowStepDraft;

    if (!draft.stepName.trim()) {
      this.toaster.error('Step name is required.');
      return;
    }

    if (
      draft.stepType === 'TestCase' &&
      draft.testCaseIds.length !== 1
    ) {
      this.toaster.error('Select exactly one test case.');
      return;
    }

    if (
      draft.stepType === 'TestCaseGroup' &&
      draft.testCaseIds.length < 2
    ) {
      this.toaster.error('Select at least two test cases.');
      return;
    }

    const allowedIds = new Set(
      this.selectedTestCases.map(x => x.testCaseId)
    );

    if (draft.testCaseIds.some(id => !allowedIds.has(id))) {
      this.toaster.error('Select test cases included in this release.');
      return;
    }

    const usedIds = new Set(
      this.workflowSteps
        .filter((_, index) => index !== this.editingWorkflowStepIndex)
        .flatMap(step => step.testCaseIds)
    );

    if (draft.testCaseIds.some(id => usedIds.has(id))) {
      this.toaster.error(
        'A test case cannot belong to multiple workflow steps.'
      );
      return;
    }

    const savedStep: IReleaseWorkflowStepDto = {
      ...draft,
      stepName: draft.stepName.trim(),
      testCaseIds: [...draft.testCaseIds],
      executionMode:
        draft.stepType === 'TestCase'
          ? 'Sequential'
          : draft.executionMode
    };

    if (this.editingWorkflowStepIndex === null) {
      this.workflowSteps.push(savedStep);
    } else {
      this.workflowSteps[this.editingWorkflowStepIndex] = savedStep;
    }

    this.normalizeWorkflowStepOrder();
    this.cancelWorkflowStep();
  }

  removeWorkflowStep(index: number): void {
    if (!this.canModifyRelease) {
      return;
    }

    this.workflowSteps.splice(index, 1);
    this.normalizeWorkflowStepOrder();
  }

  moveWorkflowStep(index: number, direction: -1 | 1): void {
    if (!this.canModifyRelease) {
      return;
    }

    const target = index + direction;

    if (target < 0 || target >= this.workflowSteps.length) {
      return;
    }

    [
      this.workflowSteps[index],
      this.workflowSteps[target]
    ] = [
        this.workflowSteps[target],
        this.workflowSteps[index]
      ];

    this.normalizeWorkflowStepOrder();
  }

  private normalizeWorkflowStepOrder(): void {
    this.workflowSteps.forEach((step, index) => {
      step.stepOrder = index + 1;
    });
  }

  getWorkflowTestCaseNames(
    step: IReleaseWorkflowStepDto
  ): string {

    return step.testCaseIds
      .map(id =>
        this.selectedTestCases.find(
          x => x.testCaseId === id
        )?.testCaseName ?? `Test Case ${id}`
      )
      .join(', ');
  }

  addNotificationRecipient(): void {
    const email = this.newRecipientEmail.trim();

    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      this.toaster.error('Enter a valid email address.');
      return;
    }

    if (
      !this.workflowNotification.recipientEmails.some(
        x => x.toLowerCase() === email.toLowerCase()
      )
    ) {
      this.workflowNotification.recipientEmails.push(email);
    }

    this.newRecipientEmail = '';
  }

  removeNotificationRecipient(email: string): void {
    this.workflowNotification.recipientEmails =
      this.workflowNotification.recipientEmails.filter(
        x => x !== email
      );
  }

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

    this.loadStatuses();

    if (this.isEdit) {
      this.loadRelease();
    } else {
      this.loadTestSuites();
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

          this.applyWorkflow(release.workflow);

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

    this.releaseSelectionsLoading = true;

    forkJoin({
      availableSuites:
        this.releaseManagementService.getTestSuites(),

      suites:
        this.releaseManagementService
          .getReleaseTestSuites(this.releaseId),

      testCases:
        this.releaseManagementService
          .getReleaseTestCases(this.releaseId)
    }).subscribe({

      next: ({ availableSuites, suites, testCases }) => {

        this.availableTestSuites = availableSuites || [];
        this.selectedTestCases = testCases || [];

        // Restore persisted Test Suite associations for both modes.
        this.selectedTestSuites = suites || [];

        this.model.testSuiteIds =
          this.selectedTestSuites.map(
            suite => suite.testSuiteId
          );


        this.model.testCaseIds =
          this.selectedTestCases.map(
            tc => tc.testCaseId
          );

        this.availableTestCases = [];

        const suiteIds = [
          ...new Set(
            this.selectedTestSuites.map(
              suite => suite.testSuiteId
            )
          )
        ];

        if (suiteIds.length === 0) {
          this.releaseSelectionsLoading = false;
          return;
        }

        forkJoin(
          suiteIds.map(id =>
            this.releaseManagementService
              .getTestCasesByTestSuite(id)
          )
        ).subscribe({

          next: results => {

            const testCaseMap =
              new Map<number, ITestCaseModel>();

            results.flat().forEach(tc => {
              testCaseMap.set(tc.testCaseId, tc);
            });

            this.availableTestCases =
              Array.from(testCaseMap.values());

            this.releaseSelectionsLoading = false;
          },

          error: () => {

            this.releaseSelectionsLoading = false;

            this.toaster.error(
              'Unable to load release test cases.'
            );
          }
        });
      },

      error: () => {

        this.releaseSelectionsLoading = false;

        this.toaster.error(
          'Unable to load release selections.'
        );
      }
    });
  }

  get releaseTestCases(): ITestCaseModel[] {

    if (this.workflowEnabled) {
      return [...this.selectedTestCases];
    }

    const selectedSuiteIds = new Set(
      this.selectedTestSuites.map(
        suite => suite.testSuiteId
      )
    );

    const testCaseMap =
      new Map<number, ITestCaseModel>();

    this.availableTestCases
      .filter(tc =>
        selectedSuiteIds.has(tc.testSuiteId)
      )
      .forEach(tc =>
        testCaseMap.set(tc.testCaseId, tc)
      );

    this.selectedTestCases.forEach(tc =>
      testCaseMap.set(tc.testCaseId, tc)
    );

    return Array.from(testCaseMap.values());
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

    if (this.workflowEnabled) {
      return this.selectedTestCases.length;
    }

    const suiteTestCaseCount =
      this.selectedTestSuites.reduce(
        (total, suite) =>
          total + (suite.testCaseCount || 0),
        0
      );

    const selectedSuiteIds = new Set(
      this.selectedTestSuites.map(
        suite => suite.testSuiteId
      )
    );

    const individualTestCaseCount =
      this.selectedTestCases.filter(
        tc => !selectedSuiteIds.has(tc.testSuiteId)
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

    if (this.workflowEnabled && !hasTestCases) {

      this.validationErrors.push(
        'Select at least one individual Test Case for Workflow Execution.'
      );

    } else if (!this.workflowEnabled && !hasTestSuites && !hasTestCases) {

      this.validationErrors.push(
        'Select at least one Test Suite or individual Test Case.'
      );
    }
    this.validateWorkflow();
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

    const hasPermission = this.isEdit
      ? this.permission?.canEdit
      : this.permission?.canCreate;

    if (!hasPermission || this.isSaving) {
      return;
    }

    if (this.releaseSelectionsLoading) {

      this.toaster.error(
        'Please wait until release selections finish loading.'
      );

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

    const user = this.authService.getLoggedInUser();

    if (!user?.userId) {
      this.toaster.error(
        'Unable to identify the logged-in user.'
      );
      return;
    }

    const request: IReleaseRequestDto = {
      ...this.model,

      testSuiteIds: [...this.model.testSuiteIds],

      testCaseIds: [...this.model.testCaseIds],

      workflow: this.buildWorkflowPayload()
    };

    this.isSaving = true;

    if (this.isEdit) {

      request.modifiedBy = user.userId;

      this.releaseManagementService
        .update(this.releaseId, request)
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

            this.handleSaveError(
              error,
              'Unable to update the release.'
            );
          }
        });

      return;
    }

    request.createdBy = user.userId;

    this.releaseManagementService
      .create(request)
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

          this.handleSaveError(
            error,
            'Unable to create the release.'
          );
        }
      });
  }

  private applyWorkflow(
    workflow?: IReleaseWorkflowDto
  ): void {

    this.workflowEnabled =
      workflow?.isEnabled ?? false;

    this.workflowSteps =
      (workflow?.steps ?? []).map(step => ({
        ...step,
        testCaseIds: [...step.testCaseIds]
      }));

    this.workflowNotification = {
      isEnabled: workflow?.notification?.isEnabled ?? false,
      recipientEmails: [
        ...(workflow?.notification?.recipientEmails ?? [])
      ],
      includeTestResults:
        workflow?.notification?.includeTestResults ?? true,
      includeExecutionLogs:
        workflow?.notification?.includeExecutionLogs ?? false,
      sendOnCompletion:
        workflow?.notification?.sendOnCompletion ?? true
    };

    this.workflowStepEditorOpen = false;
    this.editingWorkflowStepIndex = null;
  }

  cancel(): void {
    this.router.navigate(
      ['/release-management']
    );
  }

  private validateWorkflow(): void {

    if (!this.workflowEnabled) {
      return;
    }

    if (this.workflowStepEditorOpen) {
      this.validationErrors.push(
        'Save or cancel the open workflow step before saving the release.'
      );
    }

    if (this.workflowSteps.length === 0) {
      this.validationErrors.push(
        'Add at least one workflow step.'
      );
      return;
    }

    const selectedIds = new Set(
      this.selectedTestCases.map(x => x.testCaseId)
    );

    const assignedIds = new Set<number>();

    for (const step of this.workflowSteps) {

      if (!step.stepName.trim()) {
        this.validationErrors.push(
          'Every workflow step must have a name.'
        );
      }

      if (
        step.stepType === 'TestCase' &&
        step.testCaseIds.length !== 1
      ) {
        this.validationErrors.push(
          `Step "${step.stepName}" must contain exactly one test case.`
        );
      }

      if (
        step.stepType === 'TestCaseGroup' &&
        step.testCaseIds.length < 2
      ) {
        this.validationErrors.push(
          `Step "${step.stepName}" must contain at least two test cases.`
        );
      }

      for (const testCaseId of step.testCaseIds) {

        if (!selectedIds.has(testCaseId)) {
          this.validationErrors.push(
            `Step "${step.stepName}" contains a test case not selected for this release.`
          );
        }

        if (assignedIds.has(testCaseId)) {
          this.validationErrors.push(
            `Test Case ${testCaseId} is assigned to multiple workflow steps.`
          );
        }

        assignedIds.add(testCaseId);
      }
    }

    const unassignedIds = [...selectedIds].filter(
      id => !assignedIds.has(id)
    );

    if (unassignedIds.length > 0) {
      this.validationErrors.push(
        `${unassignedIds.length} selected test case(s) are not assigned to a workflow step.`
      );
    }

    if (this.workflowNotification.isEnabled) {

      if (
        this.workflowNotification.recipientEmails.length === 0
      ) {
        this.validationErrors.push(
          'Add at least one notification recipient.'
        );
      }

      if (
        !this.workflowNotification.includeTestResults &&
        !this.workflowNotification.includeExecutionLogs
      ) {
        this.validationErrors.push(
          'Select at least one report content option.'
        );
      }
    }
  }

  private buildWorkflowPayload(): IReleaseWorkflowDto {

    if (!this.workflowEnabled) {

      return {
        isEnabled: false,
        steps: [],
        notification: {
          isEnabled: false,
          recipientEmails: [],
          includeTestResults: true,
          includeExecutionLogs: false,
          sendOnCompletion: true
        }
      };
    }

    return {
      isEnabled: true,

      steps: this.workflowSteps.map(
        (step, index) => ({
          ...step,
          stepOrder: index + 1,
          testCaseIds: [...step.testCaseIds]
        })
      ),

      notification: {
        ...this.workflowNotification,
        recipientEmails: [
          ...this.workflowNotification.recipientEmails
        ]
      }
    };
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Test Case Execution Panel');
  }
}