import { CommonModule } from '@angular/common';
import {
  Component,
  OnInit,
  OnDestroy
} from '@angular/core';

import { FormsModule } from '@angular/forms';

import {
  IAuthenticationType,
  ICredentialConfigurationSummary,
  ICredentialReleaseOption,
  ICredentialTestCaseAssignment,
  IEnvironmentModel,
  ILoginUserModel,
  ILoginUserRequestDto,
  ICredentialAssignmentLoginUser,
  INavigation,
  ILoginUserRole,
  IRequiredLoginResponse,
  IRequiredLoginAssignment,
  ISaveLoginAliasAssignmentsRequest,
  ILoginAliasTestCaseAssignment
} from '@interfaces';

import {
  CommonToasterService,
  ConfirmService,
  EnvironmentService,
  LoginUserService,
  NavigationService
} from '@services';

import {
  Subject,
  debounceTime,
  distinctUntilChanged,
  takeUntil
} from 'rxjs';

import {
  AppDropdownComponent
} from 'app/core/components/app-dropdown/app-dropdown.component';

import {
  BreadcrumbComponent
} from 'app/core/components/breadcrumb/breadcrumb.component';

@Component({
  selector: 'app-credential-configuration',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    AppDropdownComponent,
    BreadcrumbComponent
  ],
  templateUrl:
    './credential-configuration.component.html',
  styleUrl:
    './credential-configuration.component.css'
})
export class CredentialConfigurationComponent
  implements OnInit, OnDestroy {

  /*
   * ==========================================================
   * ENVIRONMENT
   * ==========================================================
   */
  /* ==========================================================
   * TEST CASE PAGINATION
   * ========================================================== */


  /* ==========================================================
   * TEST CASE PAGINATION
   * ========================================================== */

  pageNumber = 1;

  pageSize = 10;

  totalCount = 0;

  totalPages = 0;

  pageSizeOptions = [10, 25, 50];

  private testCaseSearchSubject = new Subject<string>();

  private destroy$ = new Subject<void>();

  private assignmentRequestVersion = 0;

  environments: IEnvironmentModel[] = [];

  permission?: INavigation;

  selectedEnvironment?: IEnvironmentModel;

  environmentTextAccessor =
    (environment: IEnvironmentModel): string =>
      environment.environmentName ?? '';

  /* ==========================================================
  * LOGIN ALIAS ASSIGNMENTS
  * ========================================================== */

  selectedAliasTestCase:
    ILoginAliasTestCaseAssignment | null = null;

  requiredLoginResponse:
    IRequiredLoginResponse | null = null;

  loginAliasAssignments:
    IRequiredLoginAssignment[] = [];

  loadingRequiredLogins = false;

  savingLoginBindings = false;

  /*
   * ==========================================================
   * CREDENTIALS
   * ==========================================================
   */

  loginUsers: ILoginUserModel[] = [];

  selectedLoginUser:
    ILoginUserModel | null = null;

  editingLoginUserId:
    number | null = null;

  model:
    ILoginUserRequestDto =
    this.emptyModel();

  authenticationTypes:
    IAuthenticationType[] = [];

  authenticationTypeTextAccessor =
    (
      authenticationType:
        IAuthenticationType
    ): string =>
      authenticationType
        .authenticationTypeName ?? '';

  loginUserRoles:
    ILoginUserRole[] = [];

  loginUserRoleTextAccessor =
    (
      role: ILoginUserRole
    ): string =>
      role.roleName ?? '';

  /*
   * ==========================================================
   * RELEASE / TEST ASSIGNMENT
   * ==========================================================
   */

  releaseOptions:
    ICredentialReleaseOption[] = [];

  selectedReleaseId:
    number | null = null;

  releaseTextAccessor =
    (
      release:
        ICredentialReleaseOption
    ): string =>
      release.releaseName ?? '';

  testCaseAssignments:
    ILoginAliasTestCaseAssignment[] = [];

  selectedAssignmentTestCaseIds:
    number[] = [];

  primaryAssignmentTestCaseIds:
    number[] = [];

  testCaseSearch = '';

  /*
   * ==========================================================
   * SUMMARY
   * ==========================================================
   */

  summary:
    ICredentialConfigurationSummary = {
      credentialCount: 0,
      authenticationTypeCount: 0,
      assignedTestCaseCount: 0
    };

  /*
   * ==========================================================
   * STATE
   * ==========================================================
   */

  loading = false;

  isSaving = false;

  loadingAssignments = false;

  savingAssignments = false;

  showPassword = false;
  showTotpSecret = false;

  constructor(
    private envService: EnvironmentService,
    private loginUserService: LoginUserService,
    private toaster: CommonToasterService,
    private confirmService: ConfirmService,
    private navigationService: NavigationService
  ) {
  }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'CREDENTIAL_CONFIGURATION'
      );

    this.loadEnvironments();
    this.loadAuthenticationTypes();
    this.loadLoginUserRoles();

    this.testCaseSearchSubject
      .pipe(
        debounceTime(300),
        distinctUntilChanged(),
        takeUntil(this.destroy$)
      )
      .subscribe(() => {

        this.pageNumber = 1;

        this.clearLoginAliasSelection();

        this.loadTestCaseAssignments();
      });
  }

  ngOnDestroy(): void {

    this.assignmentRequestVersion++;

    this.destroy$.next();
    this.destroy$.complete();

    this.testCaseSearchSubject.complete();
  }

  /*
   * ==========================================================
   * ENVIRONMENT
   * ==========================================================
   */

  private loadEnvironments(): void {
    this.envService
      .getAll()
      .subscribe({
        next: environments => {
          this.environments =
            environments ?? [];
        },

        error: error => {
          console.error(
            'Failed to load environments:',
            error
          );

          this.environments = [];

          this.toaster.error(
            'Failed to load environments.'
          );
        }
      });
  }

  selectTestCaseForAliases(
    assignment: ILoginAliasTestCaseAssignment
  ): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.selectedAliasTestCase = assignment;

    this.requiredLoginResponse = null;

    this.loginAliasAssignments = [];

    this.loadRequiredLogins(
      assignment.assignmentTestCaseId
    );
  }

  private loadRequiredLogins(
    testCaseAssignmentId: number
  ): void {

    this.loadingRequiredLogins = true;

    this.loginUserService
      .getRequiredLogins(testCaseAssignmentId)
      .subscribe({

        next: response => {

          if (
            this.selectedAliasTestCase
              ?.assignmentTestCaseId !==
            testCaseAssignmentId
          ) {
            return;
          }

          this.requiredLoginResponse = response;

          this.loginAliasAssignments =
            (response.requiredLogins ?? [])
              .map(item => ({ ...item }));

          this.loadingRequiredLogins = false;
        },

        error: error => {

          if (
            this.selectedAliasTestCase
              ?.assignmentTestCaseId !==
            testCaseAssignmentId
          ) {
            return;
          }

          console.error(
            'Failed to load required login aliases:',
            error
          );

          this.requiredLoginResponse = null;

          this.loginAliasAssignments = [];

          this.loadingRequiredLogins = false;

          this.toaster.error(
            'Failed to load required login aliases.'
          );
        }
      });
  }

  onEnvironmentChange(): void {
    this.startAdd();

    this.loginUsers = [];

    this.selectedLoginUser = null;

    this.releaseOptions = [];

    this.selectedReleaseId = null;

    this.testCaseAssignments = [];

    this.selectedAssignmentTestCaseIds = [];

    this.testCaseSearch = '';

    this.primaryAssignmentTestCaseIds = [];

    this.assignmentRequestVersion++;

    this.pageNumber = 1;

    this.totalCount = 0;

    this.totalPages = 0;

    this.resetSummary();

    if (!this.selectedEnvironment) {
      return;
    }

    this.loadLoginUsers();

    this.loadConfigurationSummary();

    this.clearLoginAliasSelection();

    this.loadAssignmentReleases();

    // Do NOT load releases here.
    // Releases depend on the credential that the user selects.
  }

  /*
   * ==========================================================
   * AUTHENTICATION TYPES
   * ==========================================================
   */

  /*
   * ==========================================================
   * AUTHENTICATION TYPES
   * ==========================================================
   */

  private loadAuthenticationTypes(): void {
    this.loginUserService
      .getAuthenticationTypes()
      .subscribe({
        next: authenticationTypes => {
          this.authenticationTypes =
            authenticationTypes ?? [];

          this.setDefaultAuthenticationType();
        },

        error: error => {
          console.error(
            'Failed to load authentication types:',
            error
          );

          this.authenticationTypes = [];

          this.toaster.error(
            'Failed to load authentication types.'
          );
        }
      });
  }

  private setDefaultAuthenticationType(): void {
    if (
      this.editingLoginUserId != null ||
      this.model.authenticationTypeId > 0
    ) {
      return;
    }

    /*
     * Prefer Non-IOP for a new credential,
     * but never assume its database ID.
     */
    const nonIop =
      this.authenticationTypes.find(
        item =>
          item.authenticationTypeName
            ?.trim()
            .toLowerCase() ===
          'non-iop'
      );

    if (nonIop) {
      this.model.authenticationTypeId =
        nonIop.authenticationTypeId;

      return;
    }

    const firstActive =
      this.authenticationTypes.find(
        item =>
          item.isActive
      );

    this.model.authenticationTypeId =
      firstActive
        ?.authenticationTypeId ?? 0;
  }

  /*
   * ==========================================================
   * LOGIN USER ROLES
   * ==========================================================
   */

  private loadLoginUserRoles(): void {
    this.loginUserService
      .getLoginUserRoles()
      .subscribe({
        next: roles => {
          this.loginUserRoles =
            roles ?? [];
        },

        error: error => {
          console.error(
            'Failed to load login user roles:',
            error
          );

          this.loginUserRoles = [];

          this.toaster.error(
            'Failed to load login user roles.'
          );
        }
      });
  }

  /*
   * ==========================================================
   * LOGIN USERS
   * ==========================================================
   */

  loadLoginUsers(): void {
    if (!this.selectedEnvironment) {
      return;
    }

    this.loading = true;

    this.loginUserService
      .getMineForEnvironment(
        this.selectedEnvironment
          .environmentId
      )
      .subscribe({
        next: loginUsers => {
          this.loginUsers =
            loginUsers ?? [];

          /*
           * Refresh the selected row after
           * add/edit/save operations.
           */
          if (this.selectedLoginUser) {
            this.selectedLoginUser =
              this.loginUsers.find(
                item =>
                  item.loginUserId ===
                  this.selectedLoginUser
                    ?.loginUserId
              ) ?? null;
          }

          this.loading = false;
        },

        error: error => {
          console.error(
            'Failed to load login users:',
            error
          );

          this.loginUsers = [];

          this.loading = false;

          this.toaster.error(
            error?.error?.message ??
            error?.error ??
            'Failed to load login users.'
          );
        }
      });
  }

  /*
   * ==========================================================
   * ADD / EDIT
   * ==========================================================
   */

  private emptyModel():
    ILoginUserRequestDto {

    return {
      environmentId:
        this.selectedEnvironment
          ?.environmentId ?? 0,

      authenticationTypeId: 0,

      userRole: '',

      userName: '',

      password: '',

      totpSecret: '',

      isActive: true
    };
  }

  toggleTotpSecretVisibility(): void {
    this.showTotpSecret = !this.showTotpSecret;
  }

  onAuthenticationTypeChange(): void {
    this.showTotpSecret = false;

    if (
      this.selectedAuthenticationTypeName !== 'OHID IOP'
    ) {
      this.model.totpSecret = '';
    }
  }

  startAdd(): void {
    this.editingLoginUserId = null;

    this.model =
      this.emptyModel();

    this.showPassword = false;
    this.showTotpSecret = false;

    this.setDefaultAuthenticationType();
  }

  startEdit(
    loginUser: ILoginUserModel
  ): void {

    if (
      !this.permission?.canEdit ||
      !this.selectedEnvironment
    ) {
      return;
    }

    this.editingLoginUserId =
      loginUser.loginUserId;

    this.model = {
      loginUserId:
        loginUser.loginUserId,

      environmentId:
        this.selectedEnvironment
          .environmentId,

      authenticationTypeId:
        loginUser.authenticationTypeId,

      userRole:
        loginUser.userRole,

      userName:
        loginUser.userName,

      /*
       * Never return or pre-populate the
       * existing encrypted credential.
       */
      password: '',
      totpSecret: '',

      isActive:
        loginUser.isActive
    };

    this.showPassword = false;
    this.showTotpSecret = false;
  }

  cancelEdit(): void {
    this.startAdd();
  }

  togglePasswordVisibility(): void {
    this.showPassword =
      !this.showPassword;
  }

  save(): void {
    const isNew =
      this.editingLoginUserId == null;

    const hasPermission =
      isNew
        ? this.permission?.canCreate
        : this.permission?.canEdit;

    if (
      !hasPermission ||
      this.isInvalid ||
      !this.selectedEnvironment ||
      this.isSaving
    ) {
      return;
    }

    this.isSaving = true;

    this.model.environmentId =
      this.selectedEnvironment
        .environmentId;

    if (isNew) {
      this.model.isActive = true;
    }

    const request$ =
      isNew
        ? this.loginUserService
          .create(this.model)
        : this.loginUserService
          .update(this.model);

    request$.subscribe({
      next: () => {

        this.toaster.success(
          isNew
            ? 'Credential added successfully.'
            : 'Credential updated successfully.'
        );

        this.isSaving = false;

        this.startAdd();

        this.loadLoginUsers();

        this.loadConfigurationSummary();
      },

      error: error => {

        console.error(
          'Failed to save credential:',
          error
        );

        this.isSaving = false;

        this.toaster.error(
          error?.error?.message ??
          error?.error ??
          'Failed to save credential.'
        );
      }
    });
  }

  async delete(
    loginUser: ILoginUserModel
  ): Promise<void> {

    if (!this.permission?.canDelete) {
      return;
    }

    const confirmed =
      await this.confirmService.confirm(
        'Delete Credential',
        `Permanently delete "${loginUser.userRole} - ${loginUser.userName}"? ` +
        'This cannot be undone.'
      );

    if (!confirmed) {
      return;
    }

    this.loginUserService
      .hardDelete(
        loginUser.loginUserId
      )
      .subscribe({
        next: () => {

          this.toaster.success(
            'Credential deleted successfully.'
          );

          if (
            this.selectedLoginUser
              ?.loginUserId ===
            loginUser.loginUserId
          ) {
            if (
              this.loginAliasAssignments.some(
                item => item.loginUserId === loginUser.loginUserId
              )
            ) {
              this.clearLoginAliasSelection();
            }

            this.loadTestCaseAssignments();
          }

          this.loadLoginUsers();

          this.loadConfigurationSummary();
        },

        error: error => {

          console.error(
            'Failed to delete credential:',
            error
          );

          this.toaster.error(
            error?.error?.message ??
            error?.error ??
            'Failed to delete credential.'
          );
        }
      });
  }

  /*
   * ==========================================================
   * CREDENTIAL / TEST CASE ASSIGNMENT
   * ==========================================================
   */

  assignTests(
    loginUser: ILoginUserModel
  ): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.selectedLoginUser =
      loginUser;

    this.releaseOptions = [];

    this.selectedReleaseId = null;

    this.testCaseAssignments = [];

    this.selectedAssignmentTestCaseIds = [];

    this.primaryAssignmentTestCaseIds = [];

    this.testCaseSearch = '';

    this.loadReleaseOptions(
      loginUser.loginUserId
    );
  }

  private clearAssignmentSelection(): void {
    this.selectedLoginUser = null;

    this.releaseOptions = [];

    this.selectedReleaseId = null;

    this.testCaseAssignments = [];

    this.selectedAssignmentTestCaseIds = [];

    this.primaryAssignmentTestCaseIds = [];

    this.testCaseSearch = '';
  }

  /*
   * ==========================================================
   * RELEASES
   * ==========================================================
   */

  private loadReleaseOptions(
    loginUserId: number
  ): void {
    if (!this.selectedEnvironment) {
      return;
    }

    this.loginUserService
      .getReleasesForCredential(
        this.selectedEnvironment.environmentId,
        loginUserId
      )
      .subscribe({
        next: releases => {
          this.releaseOptions =
            releases ?? [];

          if (
            this.releaseOptions.length === 1
          ) {
            this.selectedReleaseId =
              this.releaseOptions[0].releaseId;

            this.loadTestCaseAssignments();
          }
        },

        error: error => {
          console.error(
            'Failed to load releases:',
            error
          );

          this.releaseOptions = [];

          this.toaster.error(
            'Failed to load releases for the selected credential.'
          );
        }
      });
  }

  onReleaseChange(
    releaseId?: number
  ): void {

    if (releaseId != null) {
      this.selectedReleaseId = releaseId;
    }

    this.assignmentRequestVersion++;

    this.testCaseAssignments = [];

    this.testCaseSearch = '';

    this.pageNumber = 1;

    this.totalCount = 0;
    this.totalPages = 0;

    this.clearLoginAliasSelection();

    if (!this.selectedReleaseId) {
      return;
    }

    this.loadTestCaseAssignments();
  }

  /* ==========================================================
 * SAVE LOGIN ALIAS BINDINGS
 * ========================================================== */

  saveLoginAliasAssignments(): void {

    if (
      !this.permission?.canEdit ||
      !this.selectedAliasTestCase ||
      this.loadingRequiredLogins ||
      this.savingLoginBindings ||
      !this.requiredLoginResponse
    ) {
      return;
    }

    const testCaseAssignmentId =
      this.selectedAliasTestCase.assignmentTestCaseId;

    /*
     * Include only aliases with selected accounts.
     *
     * Missing aliases are intentionally omitted
     * because partial assignments are supported.
     */
    const bindings = this.loginAliasAssignments
      .filter(item =>
        item.loginUserId != null &&
        item.isAssigned
      )
      .map(item => ({
        alias: item.alias,
        loginUserId: item.loginUserId!
      }));

    const request: ISaveLoginAliasAssignmentsRequest = {
      bindings
    };

    this.savingLoginBindings = true;

    this.loginUserService
      .saveLoginBindings(
        testCaseAssignmentId,
        request
      )
      .subscribe({

        next: () => {

          this.savingLoginBindings = false;

          this.toaster.success(
            'Login alias assignments saved successfully.'
          );

          /*
           * Refresh assignment status from SQL.
           */
          this.loadRequiredLogins(
            testCaseAssignmentId
          );

          /*
           * Refresh credential counts.
           */
          this.loadLoginUsers();

          this.loadConfigurationSummary();

          this.loadTestCaseAssignments();
        },

        error: error => {

          this.savingLoginBindings = false;

          console.error(
            'Failed to save login alias assignments:',
            error
          );

          this.toaster.error(
            error?.error?.message ??
            error?.error ??
            'Failed to save login alias assignments.'
          );
        }
      });
  }

  /*
   * ==========================================================
   * TEST CASE ASSIGNMENTS
   * ==========================================================
   */

  private loadTestCaseAssignments(): void {

    if (
      !this.selectedEnvironment ||
      !this.selectedReleaseId
    ) {
      return;
    }

    const environmentId =
      this.selectedEnvironment.environmentId;

    const releaseId =
      this.selectedReleaseId;

    const requestVersion =
      ++this.assignmentRequestVersion;

    this.loadingAssignments = true;

    this.loginUserService
      .getAssignmentsByRelease(
        environmentId,
        releaseId,
        this.pageNumber,
        this.pageSize,
        this.testCaseSearch.trim()
      )
      .pipe(
        takeUntil(this.destroy$)
      )
      .subscribe({

        next: response => {

          if (
            requestVersion !==
            this.assignmentRequestVersion
          ) {
            return;
          }

          this.testCaseAssignments =
            response.items ?? [];

          this.totalCount =
            response.totalCount ?? 0;

          this.totalPages =
            response.totalPages ?? 0;

          this.pageNumber =
            response.pageNumber ?? 1;

          this.pageSize =
            response.pageSize ?? 10;

          this.loadingAssignments = false;
        },

        error: error => {

          if (
            requestVersion !==
            this.assignmentRequestVersion
          ) {
            return;
          }

          console.error(
            'Failed to load test case assignments:',
            error
          );

          this.testCaseAssignments = [];

          this.totalCount = 0;
          this.totalPages = 0;

          this.loadingAssignments = false;

          this.toaster.error(
            'Failed to load test case assignments.'
          );
        }
      });
  }

  goToPage(page: number): void {

    if (
      page < 1 ||
      page > this.totalPages ||
      page === this.pageNumber ||
      this.loadingAssignments
    ) {
      return;
    }

    this.pageNumber = page;

    this.clearLoginAliasSelection();

    this.loadTestCaseAssignments();
  }

  onPageSizeChange(): void {

    this.pageNumber = 1;

    this.clearLoginAliasSelection();

    this.loadTestCaseAssignments();
  }

  get paginationStart(): number {

    if (this.totalCount === 0) {
      return 0;
    }

    return (this.pageNumber - 1) *
      this.pageSize + 1;
  }

  get paginationEnd(): number {

    return Math.min(
      this.pageNumber * this.pageSize,
      this.totalCount
    );
  }

  get filteredTestCaseAssignments():
    ILoginAliasTestCaseAssignment[] {

    return this.testCaseAssignments;
  }

  isTestCaseSelected(
    assignmentTestCaseId: number
  ): boolean {

    return this
      .selectedAssignmentTestCaseIds
      .includes(
        assignmentTestCaseId
      );
  }

  toggleTestCaseAssignment(
    assignment:
      ICredentialTestCaseAssignment
  ): void {

    if (!this.permission?.canEdit) {
      return;
    }

    const assignmentTestCaseId =
      assignment.assignmentTestCaseId;

    const selectedIndex =
      this.selectedAssignmentTestCaseIds
        .indexOf(
          assignmentTestCaseId
        );

    if (selectedIndex >= 0) {

      /*
      * Remove only the selected credential from this
      * test-case assignment.
      *
      * Other credentials remain assigned.
      */
      this.selectedAssignmentTestCaseIds
        .splice(
          selectedIndex,
          1
        );

      /*
      * A removed credential cannot remain primary.
      */
      this.removePrimaryAssignment(
        assignmentTestCaseId
      );

      return;
    }

    this.selectedAssignmentTestCaseIds
      .push(
        assignmentTestCaseId
      );

    /*
    * If this will be the first credential assigned
    * to the test case, make it primary automatically.
    */
    if (
      assignment.assignedCredentialCount === 0
    ) {
      this.setPrimaryAssignment(
        assignmentTestCaseId,
        true
      );
    }
  }

  isPrimaryAssignment(
    assignmentTestCaseId: number
  ): boolean {

    return this
      .primaryAssignmentTestCaseIds
      .includes(
        assignmentTestCaseId
      );
  }

  togglePrimaryAssignment(
    assignment:
      ICredentialTestCaseAssignment,
    event: Event
  ): void {

    event.preventDefault();
    event.stopPropagation();

    if (!this.permission?.canEdit) {
      return;
    }

    const assignmentTestCaseId =
      assignment.assignmentTestCaseId;

    /*
    * A credential must be assigned before it can
    * be made primary.
    */
    if (
      !this.isTestCaseSelected(
        assignmentTestCaseId
      )
    ) {
      this.selectedAssignmentTestCaseIds
        .push(
          assignmentTestCaseId
        );
    }

    const shouldBePrimary =
      !this.isPrimaryAssignment(
        assignmentTestCaseId
      );

    this.setPrimaryAssignment(
      assignmentTestCaseId,
      shouldBePrimary
    );
  }

  private setPrimaryAssignment(
    assignmentTestCaseId: number,
    isPrimary: boolean
  ): void {

    const index =
      this.primaryAssignmentTestCaseIds
        .indexOf(
          assignmentTestCaseId
        );

    if (isPrimary) {
      if (index < 0) {
        this.primaryAssignmentTestCaseIds
          .push(
            assignmentTestCaseId
          );
      }

      return;
    }

    if (index >= 0) {
      this.primaryAssignmentTestCaseIds
        .splice(
          index,
          1
        );
    }
  }

  private removePrimaryAssignment(
    assignmentTestCaseId: number
  ): void {

    const index =
      this.primaryAssignmentTestCaseIds
        .indexOf(
          assignmentTestCaseId
        );

    if (index >= 0) {
      this.primaryAssignmentTestCaseIds
        .splice(
          index,
          1
        );
    }
  }

  cancelAssignments(): void {
    this.selectedLoginUser = null;

    this.releaseOptions = [];

    this.selectedReleaseId = null;

    this.testCaseAssignments = [];

    this.selectedAssignmentTestCaseIds = [];

    this.primaryAssignmentTestCaseIds = [];

    this.testCaseSearch = '';
  }

  getAssignedCredentials(
    assignment:
      ICredentialTestCaseAssignment
  ): ICredentialAssignmentLoginUser[] {

    return assignment.assignedCredentials ?? [];
  }

  isCurrentSelectedCredential(
    credential:
      ICredentialAssignmentLoginUser
  ): boolean {

    return (
      credential.loginUserId ===
      this.selectedLoginUser?.loginUserId
    );
  }

  credentialDisplayName(
    credential:
      ICredentialAssignmentLoginUser
  ): string {

    return (
      `${credential.loginUserRole} · ` +
      `${credential.loginUserName}`
    );
  }

  /*
   * ==========================================================
   * SUMMARY
   * ==========================================================
   */

  private loadConfigurationSummary(): void {
    if (!this.selectedEnvironment) {
      return;
    }

    this.loginUserService
      .getConfigurationSummary(
        this.selectedEnvironment
          .environmentId
      )
      .subscribe({
        next: summary => {
          this.summary =
            summary ?? {
              credentialCount: 0,
              authenticationTypeCount: 0,
              assignedTestCaseCount: 0
            };
        },

        error: () => {
          this.resetSummary();
        }
      });
  }

  private resetSummary(): void {
    this.summary = {
      credentialCount: 0,
      authenticationTypeCount: 0,
      assignedTestCaseCount: 0
    };
  }

  /*
   * ==========================================================
   * DISPLAY HELPERS
   * ==========================================================
   */

  get selectedCredentialTitle(): string {
    if (!this.selectedLoginUser) {
      return '';
    }

    return (
      `${this.selectedLoginUser.userRole} · ` +
      `${this.selectedLoginUser.userName}`
    );
  }

  get selectedCredentialAuthenticationType():
    string {

    return this.selectedLoginUser
      ?.authenticationTypeName ?? '';
  }

  get selectedAssignmentsCount(): number {
    return this
      .selectedAssignmentTestCaseIds
      .length;
  }

  get isInvalid(): boolean {
    const isNew =
      this.editingLoginUserId == null;

    return (
      !this.selectedEnvironment ||
      !this.model.userRole?.trim() ||
      !this.model.userName?.trim() ||
      !this.model.authenticationTypeId ||
      (
        isNew &&
        !this.model.password?.trim()
      ) ||
      (
        isNew &&
        this.isIopAuthentication &&
        !this.model.totpSecret?.trim()
      )
    );
  }

  get selectedAuthenticationTypeName(): string {

    const authenticationType =
      this.authenticationTypes.find(
        item =>
          item.authenticationTypeId ===
          this.model.authenticationTypeId
      );

    return authenticationType
      ?.authenticationTypeName ?? '';
  }

  get isIopAuthentication(): boolean {
    return (
      this.selectedAuthenticationTypeName
        .trim()
        .toLowerCase() === 'ohid iop'
    );
  }

  get isEditing(): boolean {
    return this.editingLoginUserId != null;
  }

  openEnvironmentHelp(): void {
    alert(
      'Credential Configuration lets you manage your environment-specific login accounts and assign those credentials to your test case assignments.'
    );
  }

  onLoginAliasAccountChange(
    alias: string,
    loginUserId: number | null
  ): void {

    const assignment =
      this.loginAliasAssignments.find(
        item =>
          item.alias.toLowerCase() ===
          alias.toLowerCase()
      );

    if (!assignment) {
      return;
    }

    const selectedAccount =
      this.loginUsers.find(
        user =>
          user.loginUserId === loginUserId
      );

    assignment.loginUserId =
      selectedAccount?.loginUserId ?? null;

    assignment.userName =
      selectedAccount?.userName ?? null;

    assignment.userRole =
      selectedAccount?.userRole ?? null;

    assignment.isAssigned =
      selectedAccount != null &&
      selectedAccount.isActive;
  }

  get requiredAliasCount(): number {
    return this.loginAliasAssignments.length;
  }

  get assignedAliasCount(): number {
    return this.loginAliasAssignments.filter(
      item => item.isAssigned
    ).length;
  }

  get remainingAliasCount(): number {
    return this.requiredAliasCount -
      this.assignedAliasCount;
  }

  get isAliasAssignmentComplete(): boolean {
    return this.remainingAliasCount === 0;
  }

  private clearLoginAliasSelection(): void {

    this.selectedAliasTestCase = null;

    this.requiredLoginResponse = null;

    this.loginAliasAssignments = [];

    this.loadingRequiredLogins = false;

    this.savingLoginBindings = false;
  }

  loginUserTextAccessor = (
    loginUser: ILoginUserModel
  ): string => {
    return `${loginUser.userRole} · ${loginUser.userName}`;
  };

  clearSelectedAliasTestCase(): void {
    this.clearLoginAliasSelection();
  }

  private loadAssignmentReleases(): void {

    if (!this.selectedEnvironment) {
      return;
    }

    const environmentId =
      this.selectedEnvironment.environmentId;

    this.loginUserService
      .getAssignmentReleases(environmentId)
      .subscribe({

        next: releases => {

          // Ignore a response for a previous environment.
          if (
            this.selectedEnvironment?.environmentId !==
            environmentId
          ) {
            return;
          }

          this.releaseOptions = releases ?? [];

          if (this.releaseOptions.length === 1) {

            this.selectedReleaseId =
              this.releaseOptions[0].releaseId;

            this.onReleaseChange(
              this.selectedReleaseId
            );
          }
        },

        error: error => {

          if (
            this.selectedEnvironment?.environmentId !==
            environmentId
          ) {
            return;
          }

          console.error(
            'Failed to load assignment releases:',
            error
          );

          this.releaseOptions = [];

          this.toaster.error(
            'Failed to load assignment releases.'
          );
        }
      });
  }

  onTestCaseSearchChange(): void {

    this.testCaseSearchSubject.next(
      this.testCaseSearch.trim()
    );
  }
}