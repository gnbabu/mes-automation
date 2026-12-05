import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  ITestDataCopyAllRequest,
  ITestDataCopySource,
  ITestDataDocument,
  ITestDataEffectiveDocument,
  ITestDataFlowSchema,
  ITestDataJsonSaveRequest,
  ITestDataJsonSaveResult,
  ITestDataResetRequest,
  ITestDataSectionSaveRequest,
  ITestDataTestCase,
} from '@interfaces';

import { HttpService } from './http.service';

@Injectable({
  providedIn: 'root',
})
export class TestDataManagementService {

  private readonly baseUrl =
    'TestDataManagement';

  constructor(
    private readonly httpService: HttpService
  ) {}

  getMyTestCases(
    environmentId: number
  ): Observable<ITestDataTestCase[]> {
    return this.httpService.get<
      ITestDataTestCase[]
    >(
      `${this.baseUrl}/my-test-cases`,
      { environmentId }
    );
  }

  getSchema(
    testCaseAssignmentId: number
  ): Observable<ITestDataFlowSchema | null> {
    return this.httpService.get<
      ITestDataFlowSchema | null
    >(
      `${this.baseUrl}/schema`,
      { testCaseAssignmentId }
    );
  }

  getData(
    testCaseAssignmentId: number,
    environmentId: number,
    source?: ITestDataCopySource
  ): Observable<ITestDataDocument> {

    const parameters: Record<string, string | number> = {
      testCaseAssignmentId,
      environmentId,
    };

    if (source) {
      parameters['sourceTestCaseId'] =
        source.testCaseId;

      parameters['sourceReleaseId'] =
        source.releaseId;
    }

    return this.httpService.get<ITestDataDocument>(
      `${this.baseUrl}/data`,
      parameters
    );
  }

  getDocument(
    testCaseAssignmentId: number,
    environmentId: number
  ): Observable<ITestDataEffectiveDocument> {
    return this.httpService.get<
      ITestDataEffectiveDocument
    >(
      `${this.baseUrl}/document`,
      {
        testCaseAssignmentId,
        environmentId,
      }
    );
  }

  saveDocument(
    request: ITestDataJsonSaveRequest
  ): Observable<ITestDataJsonSaveResult> {
    return this.httpService.put<
      ITestDataJsonSaveResult
    >(
      `${this.baseUrl}/document`,
      request,
      undefined
    );
  }

  saveSection(
    request: ITestDataSectionSaveRequest
  ): Observable<unknown> {
    return this.httpService.put(
      `${this.baseUrl}/section`,
      request,
      undefined
    );
  }

  reset(
    request: ITestDataResetRequest
  ): Observable<{
    version?: number | null;
    sections: string[];
  }> {
    return this.httpService.post<{
      version?: number | null;
      sections: string[];
    }>(
      `${this.baseUrl}/reset`,
      request
    );
  }

  getCopySources(
    testCaseAssignmentId: number,
    environmentId: number
  ): Observable<ITestDataCopySource[]> {
    return this.httpService.get<
      ITestDataCopySource[]
    >(
      `${this.baseUrl}/copy-sources`,
      {
        testCaseAssignmentId,
        environmentId,
      }
    );
  }

  copyAll(
    request: ITestDataCopyAllRequest
  ): Observable<{
    testCaseDataId: number;
    version: number;
    copiedSections: string[];
  }> {
    return this.httpService.post<{
      testCaseDataId: number;
      version: number;
      copiedSections: string[];
    }>(
      `${this.baseUrl}/copy-all`,
      request
    );
  }
}