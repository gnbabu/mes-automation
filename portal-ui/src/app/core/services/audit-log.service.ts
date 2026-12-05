import { Injectable } from '@angular/core';
import {
  IActivityLogFilter,
  IActivityLogPagedResult,
} from '@interfaces';
import { HttpService } from '@services';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class ActivityLogService {
  constructor(private httpService: HttpService) {}

  getPaged(
    filter: IActivityLogFilter,
  ): Observable<IActivityLogPagedResult> {
    const params: Record<string, string | number> = {};

    Object.entries(filter).forEach(([key, value]) => {
      if (
        value !== undefined &&
        value !== null &&
        value !== ''
      ) {
        params[key] = value;
      }
    });

    return this.httpService.get<IActivityLogPagedResult>(
      'ActivityLog',
      params,
    );
  }

  getEntityTypes(): Observable<string[]> {
    return this.httpService.get<string[]>(
      'ActivityLog/entity-types',
    );
  }
}