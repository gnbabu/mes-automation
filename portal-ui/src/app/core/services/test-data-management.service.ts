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
  ITestDataPoolStatus,
  ITestDataPoolUploadResult,
  ITestDataPoolConfiguration,
  ITestDataPoolConfigurationSaveRequest,
  ITestDataPoolRecordPagedResult,
  ITestDataPoolRecordSaveRequest,
  ITestDataPoolRecord,
  ITestDataPoolRecordDeleteResult,
  ITestDataPoolRecordResetResult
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
  ) { }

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

  getPoolStatus(
    poolId: number,
    testCaseAssignmentId: number
  ): Observable<ITestDataPoolStatus> {

    return this.httpService.get<ITestDataPoolStatus>(
      `${this.baseUrl}/pools/${poolId}/status`,
      { testCaseAssignmentId }
    );
  }


  uploadPoolCsv(
    testCaseAssignmentId: number,
    environmentId: number,
    poolCode: string,
    file: File
  ): Observable<ITestDataPoolUploadResult> {

    const formData = new FormData();

    formData.append(
      'TestCaseAssignmentId',
      String(testCaseAssignmentId)
    );

    formData.append(
      'EnvironmentId',
      String(environmentId)
    );

    formData.append(
      'PoolCode',
      poolCode
    );

    formData.append(
      'File',
      file,
      file.name
    );

    return this.httpService.upload<ITestDataPoolUploadResult>(
      `${this.baseUrl}/pools/upload`,
      formData
    );
  }

  getPools(
    testCaseAssignmentId: number
  ): Observable<ITestDataPoolStatus[]> {

    return this.httpService.get<ITestDataPoolStatus[]>(
      `${this.baseUrl}/pools`,
      { testCaseAssignmentId }
    );
  }

  getPoolConfigurations(
    testCaseAssignmentId: number
  ): Observable<ITestDataPoolConfiguration[]> {
    return this.httpService.get<ITestDataPoolConfiguration[]>(
      `${this.baseUrl}/pools/configuration`,
      { testCaseAssignmentId }
    );
  }

  savePoolConfiguration(
    request: ITestDataPoolConfigurationSaveRequest
  ): Observable<ITestDataPoolConfiguration> {
    return this.httpService.put<ITestDataPoolConfiguration>(
      `${this.baseUrl}/pools/configuration`,
      request
    );
  }

  getPoolRecords(
    poolId: number,
    testCaseAssignmentId: number,
    pageNumber: number = 1,
    pageSize: number = 10,
    search: string = ''
  ): Observable<ITestDataPoolRecordPagedResult> {

    return this.httpService.get<ITestDataPoolRecordPagedResult>(
      `${this.baseUrl}/pools/${poolId}/records`,
      {
        testCaseAssignmentId,
        pageNumber,
        pageSize,
        search
      }
    );
  }

  createPoolRecord(
    poolId: number,
    request: ITestDataPoolRecordSaveRequest
  ): Observable<ITestDataPoolRecord> {

    return this.httpService.post<ITestDataPoolRecord>(
      `${this.baseUrl}/pools/${poolId}/records`,
      request
    );
  }

  updatePoolRecord(
    poolId: number,
    recordId: number,
    request: ITestDataPoolRecordSaveRequest
  ): Observable<ITestDataPoolRecord> {

    return this.httpService.put<ITestDataPoolRecord>(
      `${this.baseUrl}/pools/${poolId}/records/${recordId}`,
      request
    );
  }

  deletePoolRecord(
    poolId: number,
    recordId: number,
    testCaseAssignmentId: number
  ): Observable<ITestDataPoolRecordDeleteResult> {

    return this.httpService.delete<ITestDataPoolRecordDeleteResult>(
      `${this.baseUrl}/pools/${poolId}/records/${recordId}` +
      `?testCaseAssignmentId=${testCaseAssignmentId}`
    );
  }

  resetPoolRecord(
    poolId: number,
    recordId: number,
    testCaseAssignmentId: number
  ): Observable<ITestDataPoolRecordResetResult> {

    return this.httpService.post<ITestDataPoolRecordResetResult>(
      `${this.baseUrl}/pools/${poolId}/records/${recordId}/reset` +
      `?testCaseAssignmentId=${testCaseAssignmentId}`,
      {}
    );
  }

  resetAllPoolRecords(
    poolId: number,
    testCaseAssignmentId: number
  ): Observable<ITestDataPoolRecordResetResult> {

    return this.httpService.post<ITestDataPoolRecordResetResult>(
      `${this.baseUrl}/pools/${poolId}/reset-all` +
      `?testCaseAssignmentId=${testCaseAssignmentId}`,
      {}
    );
  }

}