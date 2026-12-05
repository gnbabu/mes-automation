import { Injectable } from '@angular/core';
import { IUserNotification } from '@interfaces';
import { HttpService } from '@services';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class NotificationService {

  constructor(
    private httpService: HttpService
  ) {}

  getMine(
    unreadOnly = false
  ): Observable<IUserNotification[]> {

    return this.httpService.get<IUserNotification[]>(
      'Notification',
      { unreadOnly },
      undefined,
      true
    );
  }

  getUnreadCount():
    Observable<{ count: number }> {

    return this.httpService.get<{
      count: number
    }>(
      'Notification/unread-count',
      {},
      undefined,
      true
    );
  }

  markRead(
    inAppNotificationId: number
  ): Observable<void> {

    return this.httpService.post<void>(
      `Notification/${inAppNotificationId}/mark-read`,
      {}
    );
  }

  markAllRead(): Observable<void> {

    return this.httpService.post<void>(
      'Notification/mark-all-read',
      {}
    );
  }
}