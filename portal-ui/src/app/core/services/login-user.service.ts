import { Injectable } from '@angular/core';

import {
  IAuthenticationType,
  ICredentialConfigurationSummary,
  ICredentialReleaseOption,
  ICredentialTestCaseAssignment,
  ILoginUserModel,
  ILoginUserRequestDto,
  ILoginUserTestCaseAssignmentRequest,
  ILoginUserRole
} from '@interfaces';

import {
  HttpService
} from '@services';

import {
  map,
  Observable
} from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class LoginUserService {

  constructor(
    private httpService: HttpService
  ) {
  }

  /*
   * Existing administrative endpoint.
   */
  getByEnvironment(
    environmentId: number
  ): Observable<ILoginUserModel[]> {

    return this.httpService.get<
      ILoginUserModel[]
    >(
      `LoginUser/environment/${environmentId}`
    );
  }

  /*
   * Self-service endpoint.
   *
   * Returns only credentials owned by the
   * currently authenticated portal user.
   */
  getMineForEnvironment(
    environmentId: number
  ): Observable<ILoginUserModel[]> {

    return this.httpService.get<
      ILoginUserModel[]
    >(
      `LoginUser/environment/${environmentId}/mine`
    );
  }

  /*
   * Returns active authentication options,
   * such as Non-IOP and OHID IOP.
   */
  getAuthenticationTypes():
    Observable<IAuthenticationType[]> {

    return this.httpService.get<
      IAuthenticationType[]
    >(
      'LoginUser/authentication-types'
    );
  }

  getReleasesForCredential(
    environmentId: number,
    loginUserId: number
  ): Observable<ICredentialReleaseOption[]> {
    return this.httpService.get<
      ICredentialReleaseOption[]
    >(
      `LoginUser/environment/${environmentId}` +
      `/credential/${loginUserId}/releases`
    );
  }

  /*
   * Returns AssignmentTestCase rows for the current
   * tester, environment, and release.
   *
   * loginUserId lets the API mark rows currently
   * assigned to the selected credential.
   */
  getTestCaseAssignments(
    environmentId: number,
    releaseId: number,
    loginUserId: number
  ): Observable<ICredentialTestCaseAssignment[]> {

    return this.httpService.get<
      ICredentialTestCaseAssignment[]
    >(
      'LoginUser/test-case-assignments' +
      `?environmentId=${environmentId}` +
      `&releaseId=${releaseId}` +
      `&loginUserId=${loginUserId}`
    );
  }

  /*
   * Replaces the selected credential's assignment
   * mappings for the selected release/environment.
   */
  saveTestCaseAssignments(
    request: ILoginUserTestCaseAssignmentRequest
  ): Observable<void> {

    return this.httpService.put<void>(
      `LoginUser/${request.loginUserId}/test-case-assignments`,
      request
    );
  }

  /*
   * Summary cards displayed at the top of the page.
   */
  getConfigurationSummary(
    environmentId: number
  ): Observable<ICredentialConfigurationSummary> {

    return this.httpService.get<
      ICredentialConfigurationSummary
    >(
      `LoginUser/environment/${environmentId}/configuration-summary`
    );
  }

  /*
 * Returns active login user roles
 * available for credential configuration.
 */
  getLoginUserRoles():
    Observable<ILoginUserRole[]> {

    return this.httpService.get<
      ILoginUserRole[]
    >(
      'LoginUser/roles'
    );
  }

  create(
    request: ILoginUserRequestDto
  ): Observable<void> {

    return this.httpService
      .post<{
        loginUserId: number
      }>(
        'LoginUser',
        request
      )
      .pipe(
        map(() => void 0)
      );
  }

  update(
    request: ILoginUserRequestDto
  ): Observable<void> {

    return this.httpService.put<void>(
      'LoginUser',
      request
    );
  }

  softDelete(
    id: number
  ): Observable<void> {

    return this.httpService.delete<void>(
      `LoginUser/${id}/soft`
    );
  }

  hardDelete(
    id: number
  ): Observable<void> {

    return this.httpService.delete<void>(
      `LoginUser/${id}/hard`
    );
  }
}