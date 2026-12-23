import { TemplateRef } from '@angular/core';

// grid-column.model.ts
export interface GridColumn {
  field: string;
  header: string;
  sortable?: boolean;
  cellTemplate?: TemplateRef<any> | null; // template reference name for custom cell templates
  type?: 'text' | 'number' | 'date' | 'datetime'; // optional for future extensibility
  width?: string;
}

export interface LoginRequest {
  username: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email: string;
  password: string;
  confirmPassword: string;
}

export interface IUsers {
  userId: string;
  applicationId?: string;

  userName: string;
  password?: string;

  fullName?: string;
  firstName?: string;
  lastName?: string;
  email?: string;
  phoneNumber?: string;

  roleId?: string | null;
  roleName?: string;

  isApproved: boolean;
  isLockedOut?: boolean;

  priorityId?: number;
  priorityName?: string;

  status?: number;
  statusName?: string;

  timeZoneId?: number;
  timeZoneName?: string;

  teamsProjects?: string;

  twoFactorEnabled?: boolean;

  lastLoginDate?: Date;
  lastPasswordChangedDate?: Date;
  lastLockoutDate?: Date;

  failedPasswordAttemptCount?: number;

  resetPasswordToken?: string;
  resetPasswordExpiry?: Date;

  photoDocumentId?: number;
  photoUrl?: string;

  comment?: string;

  createdBy?: string;
  createdOn?: Date;

  lastModifiedBy?: string;
  lastModifiedOn?: Date;

  isDeleted?: boolean;
  roleIds: string[];
  isSso: boolean;
}

export interface IUserFilter {
  search?: string;
  status?: number;
  role?: string;
  priority?: number;
}

export interface IUserRole {
  roleId: string;
  roleName: string;
}

export interface IUserStatus {
  statusId: number;
  statusName: string;
}

export interface ITimeZone {
  timeZoneId: number;
  timeZoneName: string;
  utcOffsetMinutes: number;
  description?: string; // optional
}

export interface IPriorityStatus {
  priorityId: number;
  priorityName: string;
}

export interface IChangePasswordRequest {
  oldPassword: string;
  newPassword: string;
}

export interface LibraryInfo {
  libraryName: string;
  classes: ClassInfo[];
}

export interface LibraryMethodInfo {
  methodName: string;
  testCaseId?: string;
  description?: string;
  priority?: string;
}

export interface ClassInfo {
  className: string;
  methods: LibraryMethodInfo[];
}

export interface IAutomationFlow {
  flowName: string;
}

export interface IAutomationDataSection {
  sectionId: number;
  flowName: string;
  sectionName: string;
  isFromModel?: boolean;
}

export interface IAutomationDataSectionRequest {
  sectionId?: number;
  sectionName: string;
  flowName: string;
}

export interface IAutomationDataRequest {
  id?: number;
  sectionId?: number;
  testContent: string;
  userId?: string;
  environmentId?: number;
}

export interface IAutomationData {
  id?: number;
  sectionId: number;
  testContent: string;
  sectionName?: string;
  userId?: number;
  environmentId?: number;
}

export interface ITestDataTestCase {
  testCaseAssignmentId: number;
  testCaseId: number;
  testCaseName: string;
  testCaseDescription?: string | null;
  entryMethod: string;
  testSuiteId: number;
  testSuiteName: string;
  activeLocationPath?: string | null;
  releaseId: number;
  releaseName: string;
  environmentId: number;
  flowName?: string | null;
}

export interface ITestDataReleaseOption {
  releaseId: number;
  releaseName: string;
}

export type TestDataFieldType =
  | 'text'
  | 'integer'
  | 'decimal'
  | 'date'
  | 'boolean'
  | 'enum';

export interface ITestDataFieldSchema {
  name: string;
  type: TestDataFieldType;
  nullable: boolean;
  options?: string[] | null;
  min?: number | null;
  max?: number | null;
  poolCode?: string | null;
  poolFieldName?: string | null;
}

export interface ITestDataEffectiveDocument {
  version?: number | null;
  document: Record<string, unknown>;
  savedSections: string[];
}

export interface ITestDataJsonSaveRequest {
  assignmentTestCaseId: number;
  environmentId: number;
  sectionName?: string | null;
  json: string;
  expectedVersion?: number | null;
}

export interface ITestDataJsonSaveResult {
  version?: number | null;
  conversions: string[];
  sections: string[];
}

export interface ITestDataResetRequest {
  assignmentTestCaseId: number;
  environmentId: number;
  sectionName?: string | null;
  expectedVersion?: number | null;
}

export interface ITestDataSectionSchema {
  sectionId: number;
  sectionName: string;
  isList: boolean;
  fields: ITestDataFieldSchema[];
  defaultRows: TestDataRow[];
}

export interface ITestDataFlowSchema {
  flowName: string;
  modelType: string;
  sections: ITestDataSectionSchema[];
  warnings: string[];
  notes?: ITestDataNote[];
}

export interface ITestDataNote {
  section?: string | null;
  field?: string | null;
  message: string;
}
export type TestDataRow = Record<string, string | null>;

export interface ITestDataSectionRows {
  sectionId: number;
  sectionName: string;
  rows: TestDataRow[];
}

export interface ITestDataDocument {
  version?: number | null;
  modifiedOn?: string | null;
  sections: ITestDataSectionRows[];
}

export interface ITestDataCopySource {
  testCaseId: number;
  testCaseName: string;
  testCaseDescription?: string;
  releaseId: number;
  testCaseAssignmentId?: number;
}

export interface ITestDataCopyAllRequest {
  assignmentTestCaseId: number;
  environmentId: number;
  expectedVersion?: number | null;
  fromEnvironmentId?: number;
  fromTestCaseId?: number;
  fromReleaseId?: number;
}

export interface ITestDataSectionSaveRequest {
  assignmentTestCaseId: number;
  environmentId: number;
  sectionId: number;
  rows: TestDataRow[];
  expectedVersion?: number | null;
}

export interface TestResultPayload {
  userId: number;
  page: number;
  pageSize: number;
  sortColumn?: string;
  sortDirection?: 'asc' | 'desc';
}

export interface PagedResult<T> {
  data: T[];
  totalCount: number;
}

export interface IPage {
  page: number; // Current page number (1-based)
  pageSize: number; // Number of items per page
  sortColumn?: string; // Optional: name of the column to sort
  sortDirection: 'ASC' | 'DESC'; // Sort direction
}

export interface ITestSuiteRequestModel {
  testSuiteId: number;
  testSuiteName: string;
}

export interface IAssignmentCreateUpdateRequest {

  assignedUser: string;

  assignedBy: string;

  assignmentStatus: string;

  assignmentBehavior:
  'add' | 'replace';

  releaseName: string;

  environment: string;

  releaseId: number;

  testCases:
  ITestCaseRequestModel[];
}

export interface ITestCaseRequestModel {
  testCaseId: number;
  testCaseDescription?: string;
  testCaseStatus: string;
  className?: string;
  libraryName?: string;
  methodName?: string;
  priority?: string;
}

export interface ITestCaseAssignmentEntity {
  assignmentId: number;
  assignmentName: string;
  assignmentStatus: string;
  assignedUser: number;
  releaseName: string;
  environment: string;
  releaseId?: number;
  environmentId?: number;
  assignedDate: string; // ISO string from API
  assignedBy: number;
  lastUpdatedDate: string; // ISO string from API
  assignedUserName?: string;
  assignedByUserName?: string;
}

// Execution Implementation
export interface ISingleRunNowRequest {
  releaseId: number;
  testCaseAssignmentId: number;
  browser: string;
}

export interface IBulkRunNowRequest {
  releaseId: number;
  testCaseAssignmentIds: number[];
  browser: string;
}

export interface ISingleScheduleRequest {
  releaseId: number;
  assignmentTestCaseId: number;
  scheduleDate: string; // ISO string
  browser: string;
  loginUserId?: number;
}

export interface IBulkScheduleRequest {
  releaseId: number;
  assignmentTestCaseIds: number[];
  scheduleDate: string; // ISO string
  browser: string;
  loginUserId?: number;
}

export interface IQueueCreateResponse {
  id: number;
  queueId: string; // GUID
}

export enum TestCaseExecutionQueueStatus {
  Queued = 1,
  Scheduled = 2,
  InProgress = 3,
  Completed = 4,
  Failed = 5,
  Cancelled = 6,
}

export enum TestCaseStatus {
  Assigned = 1,
  Queued = 2,
  Scheduled = 3,
  Executing = 4,
  Completed = 5,
  Failed = 6,
  Blocked = 7,
}

export interface ITestScreenshot {
  id: number;
  queueId: string;
  className?: string;
  methodName?: string;
  caption: string;
  screenshot: string; // Base64 string (data:image/png;base64,...)
  takenAt: string; // ISO date string
}

export interface ITestCaseExecutionLog {
  logId: number;
  assignmentId: number;
  assignmentTestCaseId: number;
  testCaseId: string;
  stepName: string;
  logMessage: string;
  logLevel: 'Info' | 'Pass' | 'Warning' | 'Fail';
  executionStatus: 'Running' | 'Passed' | 'Failed';
  screenshotId?: number;
  errorStackTrace?: string;
  createdAt: string;
}

export interface IEnvironmentModel {
  environmentId: number;
  environmentName: string;
  description?: string;
  isActive: boolean;
  createdBy: string;
  createdOn: string;
  userName: string;
  email: string;
  modifiedByName?: string | null;
  releaseCount: number;
  environmentUrl?: string | null;
  requiresAuthentication: boolean;
  enableSso: boolean;
  headerColorStart?: string;
  headerColorEnd?: string;
}

export interface IEnvironmentRequestDto {
  environmentId?: number;
  environmentName: string;
  description?: string;
  createdBy: string;
  isActive?: boolean;
  environmentUrl?: string | null;
  requiresAuthentication?: boolean;
  enableSso?: boolean;
  headerColorStart?: string;
  headerColorEnd?: string;
}

export interface ILoginUserModel {
  loginUserId: number;
  environmentId: number;
  environmentName?: string;
  portalUserId?: string;
  userRole: string;
  userName: string;
  authenticationTypeId: number;
  authenticationTypeName: string;
  assignedTestCaseCount: number;
  isActive: boolean;
  createdDateTime?: string;
  modifiedDateTime?: string;
}

export interface ILoginUserRequestDto {
  loginUserId?: number;
  environmentId: number;
  authenticationTypeId: number;
  userRole: string;
  userName: string;
  password?: string;
  totpSecret?: string;
  isActive: boolean;
}

// ============ Release Management ============
export interface IReleaseModel {
  releaseId: number;
  releaseName: string;
  version: string;
  environmentId?: number;
  environmentName: string;
  description: string;
  releaseFolderPath: string;
  releaseLifecycle: string;
  isActive: boolean;
  signOffStatus: string;
  signedOffBy: string;
  signedOffOn?: string;
  createdOn: string;
  createdBy: string;
  modifiedBy: string;
  modifiedOn?: string;
  activatedBy: string;
  activatedOn?: string;
  dllFileCount: number;
  folderReady: boolean;
  totalTests: number;
  passedTests: number;
  failedTests: number;
  skippedTests: number;
  runningTests: number;
  totalDiscoveredTests: number;
  headerColorStart?: string;
  headerColorEnd?: string;
  workflowEnabled?: boolean;
  workflow?: IReleaseWorkflowDto;
}

export interface IReleaseSignOffRequest {
  signOffStatus: 'Approved' | 'Rejected';
  signOffBy?: string;
  comments?: string;
}

export interface IReleaseActivateRequest {
  activatedBy?: string;
}

export interface IReleaseSignOff {
  releaseSignOffId: number;
  releaseId: number;
  signOffStatus: string;
  signOffBy: string;
  signOffOn?: string;
  comments: string;
  createdOn: string;
}

export interface IReleaseNotification {
  releaseNotificationId: number;
  releaseId: number;
  notificationType: string;
  recipientUserId?: number;
  recipientEmail: string;
  status: string;
  message: string;
  createdOn: string;
  sentOn?: string;
}

export interface IUserNotification {
  inAppNotificationId: number;
  notificationTypeId: number;
  notificationTypeCode: string;
  notificationSourceTypeId?: number | null;
  notificationSourceTypeCode?: string | null;
  sourceId?: number | null;
  title: string;
  message?: string | null;
  linkUrl?: string | null;
  userId: string;
  isRead: boolean;
  readOn?: string | null;
  createdOn: string;
  createdBy?: string | null;
  lastModifiedOn?: string | null;
  lastModifiedBy?: string | null;
  isActive: boolean;
}

export interface IAuditLogEntry {
  auditLogId: number;
  entityType: string;
  entityId?: number;
  entityName: string;
  action: string;
  actorUserId?: number;
  actorUserName: string;
  details?: string;
  createdOn: string;
}

export interface IAuditLogFilter {
  entityType?: string;
  entityId?: number;
  actorUserId?: number;
  action?: string;
  fromDate?: string;
  toDate?: string;
  pageNumber?: number;
  pageSize?: number;
}

export interface IAuditLogPagedResult {
  items: IAuditLogEntry[];
  totalCount: number;
}

export interface IIntervalUnit {
  intervalUnitId: number;
  intervalUnitName: string;
}

export interface IRecurringSchedule {
  executionScheduleId: number;
  executionTypeId: number;
  executionTypeName: string;
  entityId: number;
  entityName?: string;
  scheduleTypeId: number;
  recurrenceType: string;
  daysOfWeek?: string;
  dayOfMonth?: number;
  intervalValue?: number;
  intervalUnit?: number;
  environmentId?: number;
  environmentName?: string;
  browser?: string;
  timeOfDay?: string;
  startDateTime: string;
  endDateTime?: string;
  lastRunDateTime?: string;
  nextRunDateTime: string;
  isActive: boolean;
  notes?: string;
  notifyOnFailure: boolean;
  notifyOnCompletion: boolean;
  notifyOnStart: boolean;
  createdBy?: string;
  createdDateTime: string;
  modifiedBy?: string;
  modifiedDateTime?: string;
}

export interface IRecurringScheduleRunHistory {
  runHistoryId: number;
  recurringScheduleId: number;
  runDate: string;
  result: string; // 'Queued' | 'NoEligibleTestCases' | 'Paused'
  detail?: string;
  testCasesQueuedCount: number;
  resolutionStatus: string; // 'Pending' | 'Resolved' | 'NotApplicable'
  passedCount?: number;
  failedCount?: number;
  skippedCount?: number;
  resolvedOn?: string;
}

export interface IRecurringScheduleRequest {
  executionTypeId: number;
  targetIds: number[];
  environmentId: number;
  recurrenceType: string;
  daysOfWeek?: string;
  dayOfMonth?: number;
  intervalValue?: number;
  intervalUnitId?: number;
  timeOfDay: string;
  browser: string;
  endDate?: string;
  notes?: string;
  notifyOnFailure?: boolean;
  notifyOnCompletion?: boolean;
  notifyOnStart?: boolean;
}

export interface IRecurringScheduleExecutionHistory {
  executionId: number;
  executionScheduleId: number;

  executionTypeId: number;
  executionTypeName: string;

  entityId: number;
  entityName?: string;

  executionStatusId: number;
  executionStatusName: string;

  executionModeId: number;
  executionModeName: string;

  environmentId?: number;
  environmentName?: string;

  browser?: string;

  scheduledDateTime?: string;
  startedDateTime?: string;
  completedDateTime?: string;

  createdDateTime: string;
}

export interface IAssignmentOption {
  assignmentId: number;
  assignmentName: string;
  environment: string;
  environmentId?: number;
  releaseId: number;
  releaseName: string;
  releaseLifecycle: string;
}

export interface IReleaseReadiness {
  folderExists: boolean;
  dllFiles: string[];
  usableDllCount: number;
  isReady: boolean;
  message: string;
}

export interface ITestSuiteModel {
  testSuiteId: number;
  testSuiteName: string;
  version: string;
  testSuiteStatusId: string;
  status: string;
  uploadedBy: string;
  uploadDate: Date;
  approvedBy?: string;
  approvedDate?: Date;
  rejectedBy?: string;
  rejectedDate?: Date;
  sha256: string;
  isExtracted: boolean;
  releaseNotes?: string;
  isActive: boolean;
  fileName: string;
  sha256Hash: string;
}


export interface ITestSuiteUploadRequest {
  testSuiteName: string;
  version: string;
  releaseNotes: string;
  userId: number;
}

export interface ITestSuiteUploadResponse {
  testSuiteId: number;
}

export interface ITestSuiteModel {
  testSuiteId: number;
  testSuiteName: string;
  version: string;
  fileName: string;
  releaseNotes?: string;
  status: string;
  isExtracted: boolean;
  uploadDate: Date;
  approvedDate?: Date;
  uploadedBy: string;
  approvedBy?: string;
}

export interface ITestSuiteModel {
  testSuiteId: number;
  testSuiteName: string;
  version: string;
  fileName: string;
  incomingLocationPath: string;
  activeLocationPath?: string;
  archivePath?: string;
  sha256Hash: string;
  releaseNotes?: string;
  status: string;
  isExtracted: boolean;
  uploadedBy: string;
  uploadDate: Date;
  approvedBy?: string;
  approvedDate?: Date;
  testCaseCount: number;
}

export interface IReleaseRequestDto {
  releaseId?: number;
  releaseName: string;
  version: string;
  environmentId?: number;
  description?: string;
  testSuiteIds: number[];
  testCaseIds: number[];
  headerColorStart?: string;
  headerColorEnd?: string;
  createdBy?: string;
  modifiedBy?: string;
  workflow?: IReleaseWorkflowDto;
}

export interface ITestCaseModel {
  testCaseId: number;
  testSuiteId: number;
  testCaseName: string;
  testCaseDescription?: string;
  description?: string;
  entryMethod?: string;
  methodName?: string;
  displayOrder?: number;
  estimatedDurationSeconds?: number;
  isActive?: boolean;
  testCaseTypeId?: number;
  testCaseTypeName?: string;
  testCaseStatus?: string;
  assignedUserName?: string;
  selected?: boolean;
}

export interface IAssignedTestCaseModel {
  testCaseId: string;
  libraryName: string;
  className: string;
  methodName: string;
  description: string;
  priority: string;
  assignedUsers: string[];
  assignedUserName: string;
}

export interface IExecutionTestCaseModel {
  testCaseId: string;
  libraryName: string;
  className: string;
  methodName: string;
  description: string;
  priority: string;
  assignedUsers: string[];
  assignedUserName: string;
}


export interface ITestCaseTypeModel {
  testCaseTypeId: number;
  testCaseTypeName: string;
}

export interface IDashboardResponse {
  summary: IDashboardSummary;
  trend: IDashboardTrend[];
  results: IDashboardResult[];
}

export interface IDashboardSummary {
  releaseId: number;
  releaseName: string;
  releaseVersion: string;
  releaseLifecycle: string;
  totalTests: number;
  passedTests: number;
  failedTests: number;
  runningSkippedTests: number;
  totalTestsChangePercent: number;
  passedChangePercent: number;
  failedChangePercent: number;
  runningSkippedChangePercent: number;
}

export interface IDashboardExecutionOverview {
  totalTests: number;
  passedTests: number;
  failedTests: number;
  skippedTests: number;
  runningTests: number;
  notStartedTests: number;
  passedPercentage: number;
  failedPercentage: number;
  skippedPercentage: number;
  runningPercentage: number;
  notStartedPercentage: number;
}

export interface IDashboardExecutionDetails {
  startTime?: string;

  endTime?: string;

  executionDuration: string;

  testersInvolved: number;

  averageTestDuration: string;
}

export interface IDashboardTrend {
  executionDate: string;
  passedCount: number;
  failedCount: number;
  skippedCount: number;
  runningCount: number;
}

export interface IDashboardResult {
  executionId: number | null;
  testCaseAssignmentId: number;
  releaseId: number;
  environmentId: number;
  testCaseId: number;
  testCaseName: string;
  testCaseDescription: string;
  environmentName: string;
  priority: string;
  assignmentStatus: string;
  durationSeconds: number | null;
  startTime: string | null;
  endTime: string | null;
  assignedUserId: string | null;
  assignedUserName: string;
  hasScreenshots: boolean;
  hasLogs: boolean;
}

export interface IDashboardRelease {
  releaseId: number;

  releaseName: string;

  version: string;

  releaseLifecycle: string;
}

export interface IDashboardExecutionLog {
  executionLogId: number;
  executionId: number;
  testCaseAssignmentId: number;
  stepName: string;
  message: string;
  logLevel: string;
  executionStatus: string;
  screenshotId: number | null;
  errorStackTrace: string | null;
  createdDateTime: string;
}

export interface INavigation {
  navigationId: number;
  parentNavigationId?: number | null;
  navigationCode: string;
  navigationName: string;
  navigationDescription: string;
  route: string;
  icon: string;
  displayOrder: number;
  canView: boolean;
  canCreate: boolean;
  canEdit: boolean;
  canDelete: boolean;
  canExecute: boolean;
  canApprove: boolean;
}

export interface IMyRelease {
  releaseId: number;
  releaseName: string;
  version: string;
  releaseLifecycle: string;
  environmentId?: number | null;
}

export interface IMyAssignment {
  assignmentId: number;
  assignmentName: string;
  releaseId: number;
  releaseName: string;
  version: string;
  releaseLifecycle: string;
  environmentId?: number | null;
  environment: string;
}

export interface IReleaseExecutionSummary {
  totalAssigned: number;
  pendingExecution: number;
  completed: number;
}

export interface IAssignedTestCase {
  testCaseAssignmentId: number;
  testCaseId: number;

  testCaseName?: string;
  testCaseDescription: string;

  assignedUserId: string;
  assignedUserName?: string;
  assignmentStatusName: string;

  isActive: boolean;

  createdDateTime?: string;
  modifiedDateTime?: string | null;

  methodName: string;
  environment: string;
  priority: string;
  testCaseStatus: string;
  hasScreenshots: boolean;
  hasLogs: boolean;
}

export interface IReleaseDetailsSummary {
  testSuiteCount?: number;
  individualTestCaseCount?: number;
  uniqueTestCount?: number;
  estimatedExecutionMinutes?: number;

  latestExecution?: ILatestReleaseExecution | null;
}

export interface ILatestReleaseExecution {
  executionId?: number;
  executionNumber?: number | string;

  status?: string;

  startedOn?: string | Date | null;
  completedOn?: string | Date | null;

  duration?: string;
  durationSeconds?: number;

  totalTests?: number;
  passedTests?: number;
  failedTests?: number;
  skippedTests?: number;
  runningTests?: number;
}

export interface ITestCaseAssignmentHistory {
  auditId: number;
  operation: string;
  operationDisplay: string;
  dateOfAction: string | Date;
  testCaseAssignmentId: number;
  releaseId: number;
  releaseName?: string;
  environmentId: number;
  environmentName?: string;
  testCaseId: number;
  testCaseName?: string;
  assignmentStatusId: number;
  assignmentStatusName?: string;
  assignedUserId?: string;
  assignedUserName?: string;
  changedBy?: string;
  changedByName?: string;
  isActive: boolean;
  activeStatusDisplay: string;
}

export interface IExecutionEnvironment {
  environmentId: number;
  environmentName: string;
}

export interface IMyRelease {
  releaseId: number;
  releaseName: string;
  version: string;
  releaseLifecycle: string;
  environmentId?: number | null;
}

export interface IExecutionEnvironment {
  environmentId: number;
  environmentName: string;
}

export interface IDashboardEnvironment {
  environmentId: number;
  environmentName: string;
}

export interface IDropdownOption {
  id: number;
  name: string;
}

export interface IRecurringScheduleFilterOptions {
  executionTypes: IDropdownOption[];
  releaseOptions: IDropdownOption[];
  testSuiteOptions: IDropdownOption[];
  environmentOptions: IDropdownOption[];
}

export interface IAuthenticationType {
  authenticationTypeId: number;
  authenticationTypeName: string;
  description?: string;
  isActive: boolean;
}

export interface ICredentialReleaseOption {
  releaseId: number;
  releaseName: string;
}

export interface ICredentialTestCaseAssignment {
  assignmentTestCaseId: number;

  testCaseId: number;

  testCaseName: string;

  testCaseNumber?: string;

  assignedUserId?: string;

  assignedUserName?: string;

  /*
   * Every credential currently assigned to this
   * test-case assignment.
   */
  assignedCredentials:
  ICredentialAssignmentLoginUser[];

  /*
   * Convenient API values used by the page.
   */
  assignedCredentialCount: number;
  isAssignedToSelectedCredential: boolean;
  isSelectedCredentialPrimary: boolean;
}

export interface ICredentialAssignmentLoginUser {
  testCaseAssignmentLoginUserId: number;

  loginUserId: number;

  loginUserName: string;

  loginUserRole: string;

  authenticationTypeId: number;

  authenticationTypeName: string;

  isPrimary: boolean;

  isSelectedCredential: boolean;
}

export interface ILoginUserTestCaseAssignmentRequest {
  loginUserId: number;
  environmentId: number;
  releaseId: number;
  assignmentTestCaseIds: number[];
  primaryAssignmentTestCaseIds: number[];
}

export interface ICredentialConfigurationSummary {
  credentialCount: number;
  authenticationTypeCount: number;
  assignedTestCaseCount: number;
}

export interface ITestCaseExecutionHistoryPage {
  assignment: IExecutionHistoryAssignment;
  stats: IExecutionHistoryStats;
  executions: ITestCaseExecutionHistoryItem[];
}

export interface IExecutionHistoryAssignment {
  testCaseAssignmentId: number;
  testCaseId: number;
  testCaseName: string;
  testCaseDescription?: string | null;

  environmentId: number;
  environmentName: string;

  releaseId: number;
  releaseName: string;
  releaseVersion?: string | null;
}

export interface IExecutionHistoryStats {
  totalRuns: number;
  passed: number;
  failed: number;
  running: number;
}

export interface ITestCaseExecutionHistoryItem {
  executionId: number;
  executionDisplayId: string;

  testCaseAssignmentId: number;

  startedAt?: string | null;
  completedAt?: string | null;

  browser?: string | null;
  trigger: string;
  executedBy: string;

  durationSeconds?: number | null;
  durationDisplay: string;

  executionStatus: string;

  hasLogs: boolean;
  hasScreenshots: boolean;
  screenshotCount: number;
  environmentName?: string | null;
}

export interface ITestCaseExecutionDetails {
  executionId: number;
  executionDisplayId: string;

  executionStatus: string;

  startedAt?: string | null;
  completedAt?: string | null;

  browser?: string | null;
  trigger: string;
  executedBy: string;

  durationSeconds?: number | null;
  durationDisplay: string;

  errorMessage?: string | null;

  stepLogs: IExecutionHistoryStepLog[];
  screenshots: IExecutionHistoryScreenshot[];
}

export interface IExecutionHistoryStepLog {
  testCaseExecutionLogId: number;
  executionId: number;

  stepNumber?: number | null;
  description: string;

  logLevel?: string | null;
  executionStatus?: string | null;

  startedAt?: string | null;
  completedAt?: string | null;

  durationSeconds?: number | null;
  durationDisplay?: string | null;

  errorMessage?: string | null;

  hasScreenshot: boolean;
  screenshotId?: number | null;
}

export interface IExecutionHistoryScreenshot {
  executionScreenshotId: number;
  executionId: number;

  testCaseExecutionLogId?: number | null;

  fileName: string;
  contentType: string;

  capturedAt?: string | null;
  stepDescription?: string | null;

  downloadUrl?: string | null;
}

export interface IExecutionHistoryFilter {
  status: string;
  browser: string;
  dateRange: string;
  searchText: string;
}

export interface IActivityLogEntry {
  activityLogId: number;
  entityType: string;
  entityId?: number;
  entityName: string;
  action: string;
  userId?: string;
  userName: string;
  details?: string;
  createdOn: string;
  createdBy?: string;
  lastModifiedOn?: string;
  lastModifiedBy?: string;
}

export interface IActivityLogFilter {
  entityType?: string;
  entityId?: number;
  userId?: string;
  action?: string;
  fromDate?: string;
  toDate?: string;
  pageNumber?: number;
  pageSize?: number;
}

export interface IActivityLogPagedResult {
  items: IActivityLogEntry[];
  totalCount: number;
}

export interface ILoginUserRole {
  loginUserRoleId: number;
  roleName: string;
  description?: string | null;
  displayOrder: number;
  isActive: boolean;
}

export interface IReleaseExecutionGrid {
  releaseId: number;
  releaseName: string;
  version: string;
  releaseLifecycle: string;
  environmentId: number;

  testSuiteCount: number;
  testCaseCount: number;
  assignedToMeCount: number;
}

export interface IReleaseRunNowRequest {
  releaseId: number;
  browser: string;
}

export interface IExecutionHistoryEntity {
  executionTypeId: number;
  entityId: number;
  entityName: string;
  entityVersion: string;
  environmentId: number | null;

  // Test Case-specific information
  testCaseId?: number | null;
  testCaseDescription?: string | null;
  releaseId?: number | null;
  releaseName?: string | null;
  environmentName?: string | null;
}


export interface IExecutionHistoryByTypeStats {
  totalRuns: number;
  passed: number;
  failed: number;
  running: number;
}

export interface IExecutionHistoryByTypeItem {
  executionId: number;
  executionDisplayId: string;

  startedAt: string | null;
  completedAt: string | null;

  browser: string | null;
  trigger: string;
  executedBy: string;

  durationSeconds: number | null;
  durationDisplay: string;

  executionStatus: string;

  hasLogs: boolean;
  hasScreenshots: boolean;
  screenshotCount: number;
}

export interface IExecutionHistoryByTypePage {
  entity: IExecutionHistoryEntity;

  stats: IExecutionHistoryStats;

  executions: IExecutionHistoryByTypeItem[];

  totalRecords: number;

  pageNumber: number;

  pageSize: number;
}

export interface ITestSuiteExecutionGrid {
  testSuiteId: number;
  testSuiteName: string;
  version: string;

  releaseId: number;
  releaseName: string;
  releaseVersion: string;
  releaseLifecycle: string;

  environmentId: number;

  testCaseCount: number;
  assignedToMeCount: number;
}

export interface ITestSuiteRunNowRequest {
  testSuiteId: number;
  releaseId: number;
  browser: string;
}

export interface IExecutionDashboardStats {
  total: number;
  pending: number;
  completed: number;
}

export interface IPagedResult<T> {
  data: T[];
  totalRecords: number;
  pageNumber: number;
  pageSize: number;
}

export interface IPaginationParams {
  pageNumber: number;
  pageSize: number;
  sortField?: string;
  sortDirection?: 'ASC' | 'DESC';
}

export interface IExecutionHistoryQuery {
  pageNumber: number;
  pageSize: number;

  sortField?: string;
  sortDirection?: 'ASC' | 'DESC';

  status?: string;
  browser?: string;
  dateRange?: '7' | '30' | '90' | 'all';
  searchText?: string;
}

export interface IRequiredLoginAssignment {
    alias: string;
    loginUserId: number | null;
    userName: string | null;
    userRole: string | null;
    isAssigned: boolean;
}

export interface IRequiredLoginResponse {
    testCaseAssignmentId: number;
    testCaseId: number;
    testCaseName: string;

    requiredLoginCount: number;
    assignedLoginCount: number;
    remainingLoginCount: number;

    isComplete: boolean;

    requiredLogins: IRequiredLoginAssignment[];
}

export interface ILoginAliasBinding {
    alias: string;
    loginUserId: number;
}

export interface ISaveLoginAliasAssignmentsRequest {
    bindings: ILoginAliasBinding[];
}

export interface ILoginAliasTestCaseAssignment {
    assignmentTestCaseId: number;
    testCaseId: number;
    testCaseName: string;
    testCaseNumber: string;
    requiredLoginCount: number;
    assignedLoginCount: number;
    remainingLoginCount: number;
    isComplete: boolean;
    assignmentStatus:
        | 'Complete'
        | 'Partial'
        | 'NotAssigned'
        | 'NoLoginRequired';
}

export interface ILoginAliasTestCaseAssignmentPagedResult {
    items: ILoginAliasTestCaseAssignment[];
    totalCount: number;
    pageNumber: number;
    pageSize: number;
    totalPages: number;
}

export interface IExecutionVideo {
  executionVideoId: number;
  executionId: number;
  testCaseAssignmentId: number;
  loginUserId: number;
  testCaseExecutionLogId: number | null;
  caption: string | null;
  documentId: number;
  fileName: string;
  fileSizeBytes: number;
  createdOn: string;
}

export interface ITestDataPoolStatus {
  testDataPoolId: number;
  environmentId: number;
  poolCode: string;
  poolName: string;
  poolType: 'Reusable' | 'Consumable';
  recordKeyField: string;

  totalRecords: number;
  availableRecords: number;
  reservedRecords: number;
  consumedRecords: number;
  reviewRequiredRecords: number;
}

export interface ITestDataPoolUploadResult {
  status: 'Completed' | 'CompletedWithWarnings';
  success: boolean;

  testDataPoolId: number;
  totalRecords: number;
  importedRecords: number;
  skippedRecords: number;
  rejectedRecords: number;

  message: string;
}

export interface ITestDataPoolUploadError {
  status: 'Failed';
  success: false;
  message: string;
  errors: string[];
}

export interface IRequiredTestDataPool {
  poolCode: string;
  fields: string[];
  sectionNames: string[];

  status?: ITestDataPoolStatus;

  isUploading: boolean;
  uploadResult?: ITestDataPoolUploadResult;
  uploadError?: string;
}

export interface ITestDataPoolConfiguration {
  testCaseDataPoolConfigurationId: number;
  testCaseAssignmentId: number;
  environmentId: number;
  poolCode: string;
  scenarioPath: string;
  useDataPool: boolean;
}

export interface ITestDataPoolConfigurationSaveRequest {
  testCaseAssignmentId: number;
  environmentId: number;
  poolCode: string;
  scenarioPath: string;
  useDataPool: boolean;
}

export interface ITestDataPoolRecord {
  testDataPoolRecordId: number;
  testDataPoolId: number;
  recordKey: string;
  dataJson: string;
  status: string;
  isActive: boolean;
  createdOn?: string;
  lastModifiedOn?: string | null;
}

export interface ITestDataPoolRecordPagedResult {
  totalRecords: number;
  pageNumber: number;
  pageSize: number;
  records: ITestDataPoolRecord[];
}

export interface ITestDataPoolRecordSaveRequest {
  testCaseAssignmentId: number;
  dataJson: string;
}

export interface ITestDataPoolRecordDeleteResult {
  testDataPoolRecordId: number;
  isDeleted: boolean;
}

export interface ITestDataPoolRecordResetResult {
  testDataPoolId: number;
  testDataPoolRecordId: number | null;
  totalRecords: number;
  resetRecords: number;
  skippedRecords: number;
}

export interface IReleaseWorkflowDto {
  isEnabled: boolean;
  steps: IReleaseWorkflowStepDto[];
  notification: IReleaseWorkflowNotificationDto;
}

export interface IReleaseWorkflowStepDto {
  stepId?: number;
  stepOrder: number;
  stepName: string;
  stepType: 'TestCase' | 'TestCaseGroup';
  testCaseIds: number[];
  executionMode: 'Sequential' | 'Parallel';
  failureBehavior: 'Continue' | 'Stop';
}

export interface IReleaseWorkflowNotificationDto {
  isEnabled: boolean;
  recipientEmails: string[];
  includeTestResults: boolean;
  includeExecutionLogs: boolean;
  sendOnCompletion: boolean;
}

export interface IExecutionHistoryDetails {
  execution: IExecutionHistoryRun;
  testSuites: IExecutionHistoryTestSuite[];
  testCases: IExecutionHistoryTestCase[];
}

export interface IExecutionHistoryRun {
  executionId: number;
  executionDisplayId: string;
  executionTypeId: number;
  executionTypeName: string;
  entityId: number;
  executionStatus: string;
  browser: string | null;
  trigger: string;
  executedBy: string;
  startedAt: string | null;
  completedAt: string | null;
  durationSeconds: number | null;
  durationDisplay: string;
}

export interface IExecutionHistoryTestSuite {
  executionTestSuiteId: number;
  executionId: number;
  testSuiteId: number;
  testSuiteName: string;
  version: string;
  testCaseCount: number;
  passedCount: number;
  failedCount: number;
}

export interface IExecutionHistoryTestCase {
  executionTestCaseId: number;
  executionId: number;
  executionTestSuiteId: number | null;
  testCaseAssignmentId: number;
  testCaseId: number;
  testCaseName: string;
  testCaseDescription: string | null;
  releaseWorkflowStepId: number | null;
  workflowStepName: string | null;
  workflowStepOrder: number | null;
  executionStatusId: number | null;
  executionStatus: string;
  startedAt: string | null;
  completedAt: string | null;
  durationSeconds: number | null;
  errorMessage: string | null;
  executionResultId: number | null;
}