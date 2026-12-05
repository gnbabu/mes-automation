import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  IEnvironmentModel,
  IReleaseModel,
  IReleaseRequestDto,
  ITestCaseModel,
  ITestSuiteModel,
  ITestCaseTypeModel
} from '@interfaces';

import {
  HttpService
} from '@services';

@Injectable({
  providedIn: 'root'
})
export class ReleaseManagementService {

  private readonly baseUrl =
    'ReleaseManagement';

  constructor(
    private httpService: HttpService
  ) { }

  //
  // RELEASES
  //

  getAll(): Observable<IReleaseModel[]> {

    return this.httpService.get<
      IReleaseModel[]
    >(
      `${this.baseUrl}/releases`
    );
  }

  getById(
    releaseId: number
  ): Observable<IReleaseModel> {

    return this.httpService.get<
      IReleaseModel
    >(
      `${this.baseUrl}/releases/${releaseId}`
    );
  }

  create(
    model: IReleaseRequestDto
  ): Observable<IReleaseModel> {

    return this.httpService.post<
      IReleaseModel
    >(
      `${this.baseUrl}/releases`,
      model
    );
  }

  update(
    releaseId: number,
    model: IReleaseRequestDto
  ): Observable<void> {

    return this.httpService.put<void>(
      `${this.baseUrl}/releases/${releaseId}`,
      model
    );
  }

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
  // AVAILABLE TEST SUITES
  //

  getTestSuites():
    Observable<ITestSuiteModel[]> {

    return this.httpService.get<
      ITestSuiteModel[]
    >(
      `${this.baseUrl}/test-suites`
    );
  }

  toggleStatus(
    releaseId: number,
    isActive: boolean,
    modifiedBy: string
  ): Observable<void> {

    return this.httpService.put<void>(
      `${this.baseUrl}/releases/${releaseId}/status`,
      {
        isActive,
        modifiedBy
      }
    );
  }
  
  deleteRelease(
    releaseId: number,
    modifiedBy: string
  ): Observable<void> {

    return this.httpService.delete<void>(
      `${this.baseUrl}/releases/${releaseId}?modifiedBy=${encodeURIComponent(modifiedBy)}`
    );
  }

  //
  // AVAILABLE TEST CASES
  //

  getTestCases():
    Observable<ITestCaseModel[]> {

    return this.httpService.get<
      ITestCaseModel[]
    >(
      `${this.baseUrl}/test-cases`
    );
  }

  getTestCasesByTestSuite(
    testSuiteId: number
  ): Observable<ITestCaseModel[]> {

    return this.httpService.get<
      ITestCaseModel[]
    >(
      `${this.baseUrl}/test-suites/${testSuiteId}/test-cases`
    );
  }

  //
  // TEST CASE TYPES
  //

  getTestCaseTypes():
    Observable<ITestCaseTypeModel[]> {

    return this.httpService.get<
      ITestCaseTypeModel[]
    >(
      `${this.baseUrl}/test-case-types`
    );
  }

  //
  // RELEASE TEST SUITES
  //

  getReleaseTestSuites(
    releaseId: number
  ): Observable<ITestSuiteModel[]> {

    return this.httpService.get<
      ITestSuiteModel[]
    >(
      `${this.baseUrl}/releases/${releaseId}/test-suites`
    );
  }

  addReleaseTestSuite(
    releaseId: number,
    testSuiteId: number
  ): Observable<void> {

    return this.httpService.post<void>(
      `${this.baseUrl}/releases/${releaseId}/test-suites`,
      {
        testSuiteId
      }
    );
  }

  removeReleaseTestSuite(
    releaseId: number,
    testSuiteId: number
  ): Observable<void> {

    return this.httpService.delete<void>(
      `${this.baseUrl}/releases/${releaseId}/test-suites/${testSuiteId}`
    );
  }

  //
  // RELEASE TEST CASES
  //

  getReleaseTestCases(
    releaseId: number
  ): Observable<ITestCaseModel[]> {

    return this.httpService.get<
      ITestCaseModel[]
    >(
      `${this.baseUrl}/releases/${releaseId}/test-cases`
    );
  }

  addReleaseTestCase(
    releaseId: number,
    testCaseId: string
  ): Observable<void> {

    return this.httpService.post<void>(
      `${this.baseUrl}/releases/${releaseId}/test-cases`,
      {
        testCaseId
      }
    );
  }

  removeReleaseTestCase(
    releaseId: number,
    testCaseId: string
  ): Observable<void> {

    return this.httpService.delete<void>(
      `${this.baseUrl}/releases/${releaseId}/test-cases/${encodeURIComponent(testCaseId)}`
    );
  }

  //
  // RELEASE SUMMARY
  //

  getReleaseSummary(
    releaseId: number
  ): Observable<unknown> {

    return this.httpService.get<unknown>(
      `${this.baseUrl}/releases/${releaseId}/summary`
    );
  }

  activateRelease(
    releaseId: number,
    activatedBy: string
  ): Observable<void> {

    return this.httpService.put<void>(
      `${this.baseUrl}/releases/${releaseId}/activate`,
      {
        activatedBy
      }
    );
  }

}