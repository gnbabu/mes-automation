import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';

import {
  ITestSuiteModel,
  ITestCaseTypeModel,
  ITestSuiteUploadResponse
} from '@interfaces';

import { HttpService } from '@services';

@Injectable({
  providedIn: 'root',
})
export class TestSuiteService {

  constructor(
    private httpService: HttpService
  ) { }

  getAll(): Observable<ITestSuiteModel[]> {
    return this.httpService.get<ITestSuiteModel[]>('TestSuite');
  }

  getById(id: number): Observable<ITestSuiteModel> {
    return this.httpService.get<ITestSuiteModel>(
      `TestSuite/${id}`
    );
  }

  upload(formData: FormData): Observable<void> {
    return this.httpService
      .upload<ITestSuiteUploadResponse>(
        'TestSuite/upload',
        formData
      )
      .pipe(map(() => void 0));
  }

  approve(
    id: number,
    userGuid: string
  ): Observable<void> {
    return this.httpService.post<void>(
      `TestSuite/${id}/approve`,
      {
        userGuid
      }
    );
  }

  reject(
    id: number,
    userGuid: string
  ): Observable<void> {
    return this.httpService.post<void>(
      `TestSuite/${id}/reject`,
      {
        userGuid
      }
    );
  }

  delete(id: number): Observable<void> {
    return this.httpService.delete<void>(
      `TestSuite/${id}`
    );
  }

  updateReleaseNotes(
    id: number,
    releaseNotes: string
  ): Observable<void> {

    return this.httpService.put<void>(
      `TestSuite/${id}/release-notes`,
      {
        releaseNotes
      }
    );
  }

  getStatuses(): Observable<ITestCaseTypeModel[]> {
    return this.httpService.get<ITestCaseTypeModel[]>(
      'TestSuite/statuses'
    );
  }

}