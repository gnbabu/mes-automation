import { CommonModule } from '@angular/common';
import {
  Component,
  OnInit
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
  ILoginUserTestCaseAssignmentRequest,
  ICredentialAssignmentLoginUser,
  INavigation,
  ILoginUserRole
} from '@interfaces';

import {
  CommonToasterService,
  ConfirmService,
  EnvironmentService,
  LoginUserService,
  NavigationService
} from '@services';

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
  implements OnInit {

  /*
   * ==========================================================
   * ENVIRONMENT
   * ==========================================================
   */

  environments: IEnvironmentModel[] = [];

  permission?: INavigation;

  selectedEnvironment?: IEnvironmentModel;

  environmentTextAccessor =
    (environment: IEnvironmentModel): string =>
      environment.environmentName ?? '';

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
    ICredentialTestCaseAssignment[] = [];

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

    this.resetSummary();

    if (!this.selectedEnvironment) {
      return;
    }

    this.loadLoginUsers();

    this.loadConfigurationSummary();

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

      isActive: true
    };
  }

  startAdd(): void {
    this.editingLoginUserId = null;

    this.model =
      this.emptyModel();

    this.showPassword = false;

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

      isActive:
        loginUser.isActive
    };

    this.showPassword = false;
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
            this.clearAssignmentSelection();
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
      this.selectedReleaseId =
        releaseId;
    }

    this.testCaseAssignments = [];

    this.selectedAssignmentTestCaseIds = [];

    this.primaryAssignmentTestCaseIds = [];

    if (
      !this.selectedReleaseId ||
      !this.selectedLoginUser
    ) {
      return;
    }

    this.loadTestCaseAssignments();
  }

  /*
   * ==========================================================
   * TEST CASE ASSIGNMENTS
   * ==========================================================
   */

  private loadTestCaseAssignments(): void {
    if (
      !this.selectedEnvironment ||
      !this.selectedReleaseId ||
      !this.selectedLoginUser
    ) {
      return;
    }

    this.loadingAssignments = true;

    this.loginUserService
      .getTestCaseAssignments(
        this.selectedEnvironment
          .environmentId,

        this.selectedReleaseId,

        this.selectedLoginUser
          .loginUserId
      )
      .subscribe({
        next: assignments => {

          this.testCaseAssignments =
            assignments ?? [];

          /*
          * Restore all test-case assignments that already
          * include the selected credential.
          */
          this.selectedAssignmentTestCaseIds =
            this.testCaseAssignments
              .filter(
                item =>
                  item.isAssignedToSelectedCredential
              )
              .map(
                item =>
                  item.assignmentTestCaseId
              );

          /*
          * Restore test-case assignments where the selected
          * credential is currently the primary login.
          */
          this.primaryAssignmentTestCaseIds =
            this.testCaseAssignments
              .filter(
                item =>
                  item.isSelectedCredentialPrimary
              )
              .map(
                item =>
                  item.assignmentTestCaseId
              );

          this.loadingAssignments = false;
        },

        error: error => {

          console.error(
            'Failed to load test case assignments:',
            error
          );

          this.testCaseAssignments = [];

          this.selectedAssignmentTestCaseIds = [];

          this.primaryAssignmentTestCaseIds = [];

          this.loadingAssignments = false;

          this.toaster.error(
            'Failed to load test case assignments.'
          );
        }
      });
  }

  get filteredTestCaseAssignments():
    ICredentialTestCaseAssignment[] {

    const search =
      this.testCaseSearch
        ?.trim()
        .toLowerCase();

    if (!search) {
      return this.testCaseAssignments;
    }

    return this.testCaseAssignments
      .filter(
        item =>
          item.testCaseName
            ?.toLowerCase()
            .includes(search) ||

          item.testCaseNumber
            ?.toLowerCase()
            .includes(search)
      );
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

  async saveAssignments():
    Promise<void> {

    if (
      !this.permission?.canEdit ||
      !this.selectedEnvironment ||
      !this.selectedReleaseId ||
      !this.selectedLoginUser ||
      this.savingAssignments
    ) {
      return;
    }

    const request:
      ILoginUserTestCaseAssignmentRequest = {

      loginUserId:
        this.selectedLoginUser
          .loginUserId,

      environmentId:
        this.selectedEnvironment
          .environmentId,

      releaseId:
        this.selectedReleaseId,

      assignmentTestCaseIds:
        [
          ...this
            .selectedAssignmentTestCaseIds
        ],

      primaryAssignmentTestCaseIds:
        this.primaryAssignmentTestCaseIds
          .filter(
            assignmentTestCaseId =>
              this.selectedAssignmentTestCaseIds
                .includes(
                  assignmentTestCaseId
                )
          )
    };

    this.savingAssignments = true;

    this.loginUserService
      .saveTestCaseAssignments(request)
      .subscribe({
        next: () => {

          this.toaster.success(
            'Credential assignments saved successfully.'
          );

          this.savingAssignments = false;

          /*
           * Refresh both sides because the table's
           * assigned-test count may have changed.
           */
          this.loadTestCaseAssignments();

          this.loadLoginUsers();

          this.loadConfigurationSummary();
        },

        error: error => {

          console.error(
            'Failed to save test case credential assignments:',
            error
          );

          this.savingAssignments = false;

          this.toaster.error(
            error?.error?.message ??
            error?.error ??
            'Failed to save test case credential assignments.'
          );
        }
      });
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
    return (
      !this.selectedEnvironment ||
      !this.model.userRole
        ?.trim() ||
      !this.model.userName
        ?.trim() ||
      !this.model.authenticationTypeId ||
      (
        this.editingLoginUserId == null &&
        !this.model.password?.trim()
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

  get isEditing(): boolean {
    return this.editingLoginUserId != null;
  }

  openEnvironmentHelp(): void {
    alert(
      'Credential Configuration lets you manage your environment-specific login accounts and assign those credentials to your test case assignments.'
    );
  }
}