import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  ISingleRunNowRequest,
  IBulkRunNowRequest,
  ISingleScheduleRequest,
  IBulkScheduleRequest,
  IQueueCreateResponse,
  IMyRelease,
  IMyAssignment,
  IReleaseExecutionSummary,
  IAssignedTestCase,
  IExecutionEnvironment,
  IExecutionHistoryStats,
  ITestCaseExecutionDetails,
  ITestCaseExecutionHistoryItem,
  ITestCaseExecutionHistoryPage,
  IReleaseExecutionGrid,
  IReleaseRunNowRequest,
  IExecutionHistoryByTypePage,
  ITestSuiteExecutionGrid,
  ITestSuiteRunNowRequest,
  IExecutionDashboardStats,
  IPagedResult,
  IPaginationParams,
  IExecutionHistoryQuery,
  IExecutionVideo,
  IExecutionHistoryDetails
} from '@interfaces';
import { HttpService } from './http.service';

@Injectable({
  providedIn: 'root',
})
export class TestCaseExecutionService {
  constructor(private httpService: HttpService) { }

  singleRunNow(
    payload: ISingleRunNowRequest
  ): Observable<IQueueCreateResponse> {
    return this.httpService.post<IQueueCreateResponse>(
      `TestCaseExecutionQueue/single-run`,
      payload
    );
  }

  bulkRunNow(payload: IBulkRunNowRequest): Observable<{ success: boolean }> {
    return this.httpService.post<{ success: boolean }>(
      `TestCaseExecutionQueue/bulk-run`,
      payload
    );
  }

  singleSchedule(
    payload: ISingleScheduleRequest
  ): Observable<IQueueCreateResponse> {
    return this.httpService.post<IQueueCreateResponse>(
      `TestCaseExecutionQueue/single-schedule`,
      payload
    );
  }

  bulkSchedule(
    payload: IBulkScheduleRequest
  ): Observable<{ success: boolean }> {
    return this.httpService.post<{ success: boolean }>(
      `TestCaseExecutionQueue/bulk-schedule`,
      payload
    );
  }

  getExecutionHistoryPage(
    testCaseAssignmentId: number
  ): Observable<ITestCaseExecutionHistoryPage> {
    return this.httpService.get<ITestCaseExecutionHistoryPage>(
      `TestCaseExecutionQueue/execution-history/${testCaseAssignmentId}`
    );
  }

  getExecutionHistoryDetails(
    executionId: number
  ): Observable<ITestCaseExecutionDetails> {
    return this.httpService.get<ITestCaseExecutionDetails>(
      `TestCaseExecutionQueue/execution-history/details/${executionId}`
    );
  }

  getExecutionHistoryStats(
    testCaseAssignmentId: number
  ): Observable<IExecutionHistoryStats> {
    return this.httpService.get<IExecutionHistoryStats>(
      `TestCaseExecutionQueue/execution-history/${testCaseAssignmentId}/stats`
    );
  }


  getExecutionScreenshot(
    executionScreenshotId: number
  ): Observable<Blob> {
    return this.httpService.getBlob(
      `TestCaseExecutionQueue/execution-history/screenshots/${executionScreenshotId}`
    );
  }

  getExecutionHistoryRuns(
    testCaseAssignmentId: number
  ): Observable<ITestCaseExecutionHistoryItem[]> {
    return this.httpService.get<ITestCaseExecutionHistoryItem[]>(
      `TestCaseExecutionQueue/execution-history/${testCaseAssignmentId}/runs`
    );
  }

  getMyReleases(): Observable<IMyRelease[]> {
    return this.httpService.get<IMyRelease[]>(
      'TestCaseExecutionQueue/my-releases'
    );
  }

  getMyAssignments(releaseId: number) {
    return this.httpService.get<IMyAssignment[]>(
      `TestCaseExecutionQueue/my-assignments/${releaseId}`
    );
  }

  getReleaseSummary(releaseId: number) {
    return this.httpService.get<IReleaseExecutionSummary>(
      `TestCaseExecutionQueue/release-summary/${releaseId}`
    );
  }

  getReleaseTestCases(
    releaseId: number,
    pagination: IPaginationParams
  ): Observable<IPagedResult<IAssignedTestCase>> {

    const params = new URLSearchParams({
      pageNumber: pagination.pageNumber.toString(),
      pageSize: pagination.pageSize.toString(),
      sortField: pagination.sortField || 'methodName',
      sortDirection: pagination.sortDirection || 'ASC'
    });

    return this.httpService.get<IPagedResult<IAssignedTestCase>>(
      `TestCaseExecutionQueue/release-test-cases/${releaseId}?${params.toString()}`
    );
  }

  getMyEnvironments() {
    return this.httpService.get<IExecutionEnvironment[]>(
      'TestCaseExecutionQueue/my-environments'
    );
  }

  getReleasesByEnvironment(environmentId: number) {
    return this.httpService.get<IMyRelease[]>(
      `TestCaseExecutionQueue/environment-releases/${environmentId}`
    );
  }

  getReleaseExecutionGrid(
    environmentId: number,
    pagination: IPaginationParams
  ): Observable<IPagedResult<IReleaseExecutionGrid>> {

    const params = new URLSearchParams({
      pageNumber: pagination.pageNumber.toString(),
      pageSize: pagination.pageSize.toString(),
      sortField: pagination.sortField || 'releaseName',
      sortDirection: pagination.sortDirection || 'ASC'
    });

    return this.httpService.get<IPagedResult<IReleaseExecutionGrid>>(
      `TestCaseExecutionQueue/release-grid/${environmentId}?${params.toString()}`
    );
  }

  releaseRunNow(
    payload: IReleaseRunNowRequest
  ): Observable<IQueueCreateResponse> {

    return this.httpService.post<IQueueCreateResponse>(
      'TestCaseExecutionQueue/release-run',
      payload
    );

  }

  getExecutionHistoryByType(
    executionTypeId: 1 | 2 | 3,
    entityId: number,
    query: IExecutionHistoryQuery
  ): Observable<IExecutionHistoryByTypePage> {

    const params = new URLSearchParams({
      pageNumber: query.pageNumber.toString(),
      pageSize: query.pageSize.toString(),
      sortField: query.sortField || 'executionId',
      sortDirection: query.sortDirection || 'DESC',
      dateRange: query.dateRange || '30'
    });

    if (query.status) {
      params.set('status', query.status);
    }

    if (query.browser) {
      params.set('browser', query.browser);
    }

    if (query.searchText?.trim()) {
      params.set('searchText', query.searchText.trim());
    }

    return this.httpService.get<IExecutionHistoryByTypePage>(
      `TestCaseExecutionQueue/execution-history/by-type/${executionTypeId}/${entityId}?${params.toString()}`
    );
  }

  getTestSuiteExecutionGrid(
    environmentId: number,
    pagination: IPaginationParams
  ): Observable<IPagedResult<ITestSuiteExecutionGrid>> {

    const params = new URLSearchParams({
      pageNumber: pagination.pageNumber.toString(),
      pageSize: pagination.pageSize.toString(),
      sortField: pagination.sortField || 'releaseName',
      sortDirection: pagination.sortDirection || 'ASC'
    });

    return this.httpService.get<IPagedResult<ITestSuiteExecutionGrid>>(
      `TestCaseExecutionQueue/test-suite-grid/${environmentId}?${params.toString()}`
    );
  }

  testSuiteRunNow(
    payload: ITestSuiteRunNowRequest
  ): Observable<IQueueCreateResponse> {

    return this.httpService.post<IQueueCreateResponse>(
      'TestCaseExecutionQueue/test-suite-run',
      payload
    );

  }

  getExecutionDashboardStats(
    environmentId: number,
    executionTypeId: 1 | 2
  ): Observable<IExecutionDashboardStats> {

    return this.httpService.get<IExecutionDashboardStats>(
      `TestCaseExecutionQueue/dashboard-stats/${environmentId}/${executionTypeId}`
    );

  }

  getExecutionVideos(
    executionId: number
  ): Observable<IExecutionVideo[]> {

    return this.httpService.get<IExecutionVideo[]>(
      `ExecutionVideo/execution/${executionId}`
    );

  }

  getExecutionVideo(
    executionVideoId: number
  ): Observable<Blob> {

    return this.httpService.getBlob(
      `ExecutionVideo/${executionVideoId}`
    );

  }

  getExecutionVideoCount(
    executionId: number
  ): Observable<{ count: number }> {

    return this.httpService.get<{ count: number }>(
      `ExecutionVideo/execution/${executionId}/count`
    );

  }

  getExecutionHistoryDetailsByType(
    executionId: number
  ): Observable<IExecutionHistoryDetails> {

    return this.httpService.get<IExecutionHistoryDetails>(
      `TestCaseExecutionQueue/execution-history/details-by-type/${executionId}`
    );
  }

  getChildTestCaseExecutionDetails(
    executionId: number,
    executionTestCaseId: number
  ): Observable<ITestCaseExecutionDetails> {

    return this.httpService.get<ITestCaseExecutionDetails>(
      `TestCaseExecutionQueue/execution-history/${executionId}/test-cases/${executionTestCaseId}/details`
    );
  }

}
