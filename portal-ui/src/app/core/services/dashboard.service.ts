import { Injectable } from '@angular/core';
import {
  IDashboardExecutionOverview,
  IDashboardRelease,
  IDashboardSummary,
  IDashboardTrend,
  IDashboardExecutionDetails,
  IDashboardResult,
  IDashboardExecutionLog,
  IDashboardEnvironment
} from '@interfaces';
import { HttpService } from '@services';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class DashboardService {

  constructor(
    private httpService: HttpService
  ) {}

  getReleases(): Observable<IDashboardRelease[]> {
    return this.httpService.get<IDashboardRelease[]>(
      `Dashboard/releases`
    );
  }

  getSummary(
    releaseId: number,
    environmentId: number
  ): Observable<IDashboardSummary> {
    return this.httpService.get<IDashboardSummary>(
      `Dashboard/summary/release/${releaseId}/environment/${environmentId}`
    );
  }

  getExecutionOverview(
    releaseId: number,
    environmentId: number
  ): Observable<IDashboardExecutionOverview> {
    return this.httpService.get<IDashboardExecutionOverview>(
      `Dashboard/execution-overview/release/${releaseId}/environment/${environmentId}`
    );
  }

  getEnvironments(): Observable<IDashboardEnvironment[]> {
    return this.httpService.get<IDashboardEnvironment[]>(
      'Dashboard/environments'
    );
  }

  getReleasesByEnvironment(
    environmentId: number
  ): Observable<IDashboardRelease[]> {
    return this.httpService.get<IDashboardRelease[]>(
      `Dashboard/releases/environment/${environmentId}`
    );
  }

  getExecutionTrend(
    releaseId: number,
    environmentId: number
  ): Observable<IDashboardTrend[]> {
    return this.httpService.get<IDashboardTrend[]>(
      `Dashboard/execution-trend/release/${releaseId}/environment/${environmentId}`
    );
  }

  getExecutionDetails(
    releaseId: number,
    environmentId: number
  ): Observable<IDashboardExecutionDetails> {
    return this.httpService.get<IDashboardExecutionDetails>(
      `Dashboard/execution-details/release/${releaseId}/environment/${environmentId}`
    );
  }

  getResults(
    releaseId: number,
    environmentId: number
  ): Observable<IDashboardResult[]> {
    return this.httpService.get<IDashboardResult[]>(
      `Dashboard/results/release/${releaseId}/environment/${environmentId}`
    );
  }

  getExecutionLogs(
    releaseId: number,
    environmentId: number
  ): Observable<IDashboardExecutionLog[]> {
    return this.httpService.get<IDashboardExecutionLog[]>(
      `Dashboard/execution-logs/release/${releaseId}/environment/${environmentId}`
    );
  }
}