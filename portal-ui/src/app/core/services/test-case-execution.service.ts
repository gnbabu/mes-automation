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
  ITestCaseExecutionHistoryPage
} from '@interfaces';
import { HttpService } from './http.service';

@Injectable({
  providedIn: 'root',
})
export class TestCaseExecutionService {
  constructor(private httpService: HttpService) {}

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

  getReleaseTestCases(releaseId: number) {
    return this.httpService.get<IAssignedTestCase[]>(
      `TestCaseExecutionQueue/release-test-cases/${releaseId}`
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
}
