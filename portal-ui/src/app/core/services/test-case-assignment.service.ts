import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  IAssignedTestCase,
  IAssignmentCreateUpdateRequest,
  IEnvironmentModel,
  IReleaseModel,
  ITestCaseAssignmentEntity,
  ITestCaseModel,
  ITestSuiteModel,
  IUsers,
  ITestCaseAssignmentHistory
} from '@interfaces';

import {
  HttpService
} from '@services';

@Injectable({
  providedIn: 'root'
})
export class TestCaseAssignmentService {

  private readonly baseUrl =
    'TestCaseAssignments';

  constructor(
    private httpService: HttpService
  ) { }

  //
  // ENVIRONMENTS
  //

  getEnvironments():
    Observable<IEnvironmentModel[]> {

    return this.httpService.get<
      IEnvironmentModel[]
    >(
      `${this.baseUrl}/environments`
    );
  }

  //
  // RELEASES
  //

  getReleasesByEnvironment(
    environmentId: number
  ): Observable<IReleaseModel[]> {

    return this.httpService.get<
      IReleaseModel[]
    >(
      `${this.baseUrl}/releases-by-environment/${environmentId}`
    );
  }

  //
  // USERS
  //

  getUsers():
    Observable<IUsers[]> {

    return this.httpService.get<
      IUsers[]
    >(
      `${this.baseUrl}/users`
    );
  }

  //
  // TEST SUITES
  //

  getTestSuitesByRelease(
    releaseId: number
  ): Observable<ITestSuiteModel[]> {

    return this.httpService.get<
      ITestSuiteModel[]
    >(
      `${this.baseUrl}/test-suites-by-release/${releaseId}`
    );
  }

  //
  // TEST CASES
  //

getReleaseTestCasesByTestSuite(
  releaseId: number,
  testSuiteId: number
): Observable<ITestCaseModel[]> {

  return this.httpService.get<ITestCaseModel[]>(
    `${this.baseUrl}/releases/${releaseId}` +
    `/test-suites/${testSuiteId}/test-cases`
  );
}

  //
  // ASSIGNMENTS
  //

  getAssignmentsByRelease(
    releaseId: number,
    includeInactive: boolean
  ): Observable<IAssignedTestCase[]> {

    return this.httpService.get<
      IAssignedTestCase[]
    >(
      `${this.baseUrl}/release/${releaseId}` +
      `?includeInactive=${includeInactive}`
    );
  }

  getAllAssignedTestCasesForRelease(
    releaseId: number
  ): Observable<IAssignedTestCase[]> {

    return this.httpService.get<
      IAssignedTestCase[]
    >(
      `${this.baseUrl}/release-assigned-testcases` +
      `?releaseId=${releaseId}`
    );
  }

  getAssignmentsByUserId(
    userId: string
  ): Observable<ITestCaseAssignmentEntity[]> {

    return this.httpService.get<
      ITestCaseAssignmentEntity[]
    >(
      `${this.baseUrl}/assigned-to/${userId}`
    );
  }

  saveAssignment(
    request: IAssignmentCreateUpdateRequest
  ): Observable<{
    message: string;
    lockedCount: number;
  }> {

    return this.httpService.post<{
      message: string;
      lockedCount: number;
    }>(
      `${this.baseUrl}/create-or-update`,
      request
    );
  }

  unassignTestCase(
    testCaseAssignmentId: number,
    modifiedBy: string
  ): Observable<{
    message: string;
  }> {

    return this.httpService.put<{
      message: string;
    }>(
      `${this.baseUrl}/${testCaseAssignmentId}/unassign`,
      {
        modifiedBy
      }
    );
  }

  //
  // ASSIGNMENT HISTORY
  //

  getAssignmentHistoryByEnvironmentAndRelease(
    environmentId: number,
    releaseId: number
  ): Observable<ITestCaseAssignmentHistory[]> {

    return this.httpService.get<
      ITestCaseAssignmentHistory[]
    >(
      `${this.baseUrl}/history/environment/${environmentId}` +
      `/release/${releaseId}`
    );
  }


  getAssignmentHistoryByAssignmentId(
    testCaseAssignmentId: number
  ): Observable<ITestCaseAssignmentHistory[]> {

    return this.httpService.get<
      ITestCaseAssignmentHistory[]
    >(
      `${this.baseUrl}/history/assignment/${testCaseAssignmentId}`
    );
  }
}