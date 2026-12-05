import { Injectable } from '@angular/core';
import {
  IAssignmentOption,
  IRecurringSchedule,
  IIntervalUnit,
  IRecurringScheduleExecutionHistory,
  IRecurringScheduleRequest,
  IRecurringScheduleRunHistory,
  IRecurringScheduleFilterOptions
} from '@interfaces';
import { HttpService } from '@services';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class RecurringScheduleService {
  constructor(private httpService: HttpService) {}

  getAll(): Observable<IRecurringSchedule[]> {
    return this.httpService.get<IRecurringSchedule[]>('RecurringSchedule');
  }

  getById(id: number): Observable<IRecurringSchedule> {
    return this.httpService.get<IRecurringSchedule>(`RecurringSchedule/${id}`);
  }

  create(request: IRecurringScheduleRequest): Observable<{ recurringScheduleId: number }> {
    return this.httpService.post<{ recurringScheduleId: number }>('RecurringSchedule', request);
  }

  update(id: number, request: IRecurringScheduleRequest): Observable<any> {
    return this.httpService.put<any>(`RecurringSchedule/${id}`, request);
  }

  pause(id: number): Observable<any> {
    return this.httpService.post<any>(`RecurringSchedule/${id}/pause`, {});
  }

  resume(id: number): Observable<any> {
    return this.httpService.post<any>(`RecurringSchedule/${id}/resume`, {});
  }

  delete(id: number): Observable<any> {
    return this.httpService.delete<any>(`RecurringSchedule/${id}`);
  }

  getExecutionHistory(
    id: number
  ): Observable<IRecurringScheduleExecutionHistory[]> {
    return this.httpService.get<
      IRecurringScheduleExecutionHistory[]
    >(
      `RecurringSchedule/${id}/execution-history`
    );
  }

  getTargets(executionType: number): Observable<any[]> {
    return this.httpService.get<any[]>(
      `RecurringSchedule/targets?executionType=${encodeURIComponent(executionType)}`
    );
  }

  getFilterOptions():
    Observable<IRecurringScheduleFilterOptions> {

    return this.httpService.get(
      'RecurringSchedule/filter-options'
    );
  }

  getIntervalUnits(): Observable<IIntervalUnit[]> {
    return this.httpService.get<IIntervalUnit[]>(
      'RecurringSchedule/interval-units'
    );
  }
}
