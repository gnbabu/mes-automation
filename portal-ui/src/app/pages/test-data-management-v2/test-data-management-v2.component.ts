import { CommonModule } from '@angular/common';
import {
  Component,
  HostListener,
  OnInit,
  ViewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

import {
  IEnvironmentModel,
  ITestDataTestCase,
  ITestDataReleaseOption,
  INavigation
} from '@interfaces';

import {
  AuthService,
  CommonToasterService,
  ConfirmService,
  EnvironmentService,
  TestDataManagementService,
  NavigationService
} from '@services';

import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';

import { IConfirmsUnsavedChanges } from '../../core/guards/unsaved-changes.guard';

import {
  ModelTestDataComponent,
} from '../test-data-management/model-test-data/model-test-data.component';

@Component({
  selector: 'app-test-data-management-v2',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    AppDropdownComponent,
    ModelTestDataComponent,
  ],
  templateUrl: './test-data-management-v2.component.html',
  styleUrl: './test-data-management-v2.component.css',
})
export class TestDataManagementV2Component
  implements OnInit, IConfirmsUnsavedChanges {

  environments: IEnvironmentModel[] = [];
  testCases: ITestDataTestCase[] = [];
  permission?: INavigation;

  releases: ITestDataReleaseOption[] = [];
  private allTestCases: ITestDataTestCase[] = [];
  selectedRelease?: ITestDataReleaseOption;

  selectedEnvironment?: IEnvironmentModel;
  selectedTestCase?: ITestDataTestCase;

  private confirmedRelease?: ITestDataReleaseOption;
  private confirmedEnvironment?: IEnvironmentModel;
  private confirmedTestCase?: ITestDataTestCase;

  environmentsLoading = false;
  testCasesLoading = false;
  testCasesError = false;

  @ViewChild(ModelTestDataComponent)
  modelEditor?: ModelTestDataComponent;

  testCaseLabel = (testCase: ITestDataTestCase): string => {
    return [
      testCase.testCaseId,
      testCase.testCaseName,
      testCase.testCaseDescription,
    ]
      .filter(Boolean)
      .join(' - ');
  };

  constructor(
    private readonly authService: AuthService,
    private readonly environmentService: EnvironmentService,
    private readonly testDataService: TestDataManagementService,
    private readonly toaster: CommonToasterService,
    private readonly confirmService: ConfirmService,
    private readonly navigationService: NavigationService
  ) {}

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'TEST_DATA_MANAGEMENT'
      );

    if (!this.permission?.canView) {

      this.toaster.error(
        'You do not have permission to access this page.'
      );

      return;
    }

    this.loadEnvironments();
  }

  loadEnvironments(): void {
    this.environmentsLoading = true;

    this.environmentService.getAll().subscribe({
      next: (response) => {
        this.environmentsLoading = false;

        this.environments = (response ?? [])
          .filter((environment) => environment.isActive)
          .sort((a, b) =>
            a.environmentName.localeCompare(b.environmentName)
          );
      },
      error: (error) => {
        this.environmentsLoading = false;

        console.error('Error loading environments:', error);

        this.toaster.error(
          'Failed to load environments. Please refresh and try again.'
        );
      },
    });
  }

  async onEnvironmentChange(): Promise<void> {
    const previousEnvironment = this.confirmedEnvironment;

    if (
      this.hasUnsavedChanges() &&
      !(await this.confirmDiscardChanges())
    ) {
      this.selectedEnvironment = previousEnvironment;
      return;
    }

    this.confirmedEnvironment = this.selectedEnvironment;

    this.selectedRelease = undefined;
    this.confirmedRelease = undefined;

    this.selectedTestCase = undefined;
    this.confirmedTestCase = undefined;

    this.releases = [];
    this.allTestCases = [];
    this.testCases = [];

    this.testCasesError = false;

    this.testCases = [];
    this.testCasesError = false;

    if (!this.selectedEnvironment) {
      return;
    }

    this.loadTestCases(
      this.selectedEnvironment.environmentId
    );
  }

  async onReleaseChange(): Promise<void> {
    const previousRelease = this.confirmedRelease;

    if (
      this.hasUnsavedChanges() &&
      !(await this.confirmDiscardChanges())
    ) {
      this.selectedRelease = previousRelease;
      return;
    }

    this.confirmedRelease = this.selectedRelease;

    // Changing release clears the previously selected test case.
    this.selectedTestCase = undefined;
    this.confirmedTestCase = undefined;

    // Nothing selected, so don't show any test cases.
    if (!this.selectedRelease) {
      this.testCases = [];
      return;
    }

    // Show only test cases belonging to the selected release.
    this.testCases = this.allTestCases
      .filter(
        testCase =>
          testCase.releaseId ===
          this.selectedRelease!.releaseId
      )
      .sort((a, b) =>
        this.testCaseLabel(a).localeCompare(
          this.testCaseLabel(b)
        )
      );
  }

  async onTestCaseChange(): Promise<void> {
    const previousTestCase = this.confirmedTestCase;

    if (
      this.hasUnsavedChanges() &&
      !(await this.confirmDiscardChanges())
    ) {
      this.selectedTestCase = previousTestCase;
      return;
    }

    this.confirmedTestCase = this.selectedTestCase;
  }

  loadTestCases(environmentId?: number): void {
    const targetEnvironmentId =
      environmentId ??
      this.selectedEnvironment?.environmentId;

    if (!targetEnvironmentId) {
      return;
    }

    this.testCasesLoading = true;
    this.testCasesError = false;
    this.testCases = [];

    this.testDataService
      .getMyTestCases(targetEnvironmentId)
      .subscribe({
        next: (response) => {
          /*
           * Ignore a stale response if the user switched
           * environments while the request was running.
           */
          if (
            this.selectedEnvironment?.environmentId !==
            targetEnvironmentId
          ) {
            return;
          }

          this.testCasesLoading = false;

          /*
           * Do not filter by flowName here.
           *
           * The test case assignment should be enough for
           * the backend to resolve:
           *
           * DLL
           * class
           * method
           * TestDataModel
           * reflected schema
           */
            this.allTestCases = response ?? [];

            const releaseMap = new Map<
              number,
              ITestDataReleaseOption
            >();

            this.allTestCases.forEach((testCase) => {

              if (!testCase.releaseId) {
                return;
              }

              if (!releaseMap.has(testCase.releaseId)) {
                releaseMap.set(
                  testCase.releaseId,
                  {
                    releaseId: testCase.releaseId,
                    releaseName:
                      testCase.releaseName ||
                      `Release ${testCase.releaseId}`,
                  }
                );
              }
            });

            this.releases = Array.from(
              releaseMap.values()
            ).sort((a, b) =>
              a.releaseName.localeCompare(
                b.releaseName
              )
            );

            /*
            * Don't show test cases yet.
            * They will be populated after choosing a Release.
            */
            this.testCases = [];
        },
        error: (error) => {
          if (
            this.selectedEnvironment?.environmentId !==
            targetEnvironmentId
          ) {
            return;
          }

          this.testCasesLoading = false;
          this.testCasesError = true;

          console.error(
            'Error loading assigned test cases:',
            error
          );

          this.toaster.error(
            'Failed to load assigned test cases.'
          );
        },
      });
  }

  clearSelection(): void {
    if (this.hasUnsavedChanges()) {
      return;
    }

    this.selectedTestCase = undefined;
    this.confirmedTestCase = undefined;
  }

  get isReadOnly(): boolean {
    return !this.permission?.canCreate &&
          !this.permission?.canEdit;
  }

  hasUnsavedChanges(): boolean {
    return (
      this.modelEditor?.hasUnsavedChanges() ??
      false
    );
  }

  confirmDiscardChanges(): Promise<boolean> {
    return this.confirmService.confirm(
      'Discard Unsaved Changes?',
      'You have unsaved test data changes. Leaving now will discard them. Continue?'
    );
  }

  @HostListener(
    'window:beforeunload',
    ['$event']
  )
  onBeforeUnload(
    event: BeforeUnloadEvent
  ): void {
    if (this.hasUnsavedChanges()) {
      event.preventDefault();
    }
  }
}