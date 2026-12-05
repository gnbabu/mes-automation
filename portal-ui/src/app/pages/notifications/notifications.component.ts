import { CommonModule } from '@angular/common';
import { Component, OnInit, TemplateRef, ViewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { GridColumn, IUserNotification } from '@interfaces';
import { CommonToasterService, NotificationService } from '@services';
import { DataGridComponent } from 'app/core/components/data-grid/data-grid.component';
import { pairBadgeTextColor } from 'app/core/utils/badge-class.util';

@Component({
  standalone: true,
  selector: 'app-notifications',
  imports: [CommonModule, FormsModule, RouterModule, DataGridComponent],
  templateUrl: './notifications.component.html',
  styleUrl: './notifications.component.css',
})
export class NotificationsComponent implements OnInit {
  @ViewChild('titleTemplate', { static: true })
  titleTemplate!: TemplateRef<any>;

  @ViewChild('typeTemplate', { static: true })
  typeTemplate!: TemplateRef<any>;

  @ViewChild('statusTemplate', { static: true })
  statusTemplate!: TemplateRef<any>;

  @ViewChild('dateTemplate', { static: true })
  dateTemplate!: TemplateRef<any>;

  columns: GridColumn[] = [];
  notifications: IUserNotification[] = [];
  loading = false;
  unreadOnly = false;
  unreadCount = 0;

  constructor(
    private notificationService: NotificationService,
    private router: Router,
    private toaster: CommonToasterService,
  ) { }

  ngOnInit(): void {
    this.setupColumns();
    this.load();
    this.loadUnreadCount();
  }

  private setupColumns(): void {
    this.columns = [
      {
        field: 'notificationTypeCode',
        header: 'Type',
        sortable: true,
        cellTemplate: this.typeTemplate,
        width: '180px'
      },
      {
        field: 'title',
        header: 'Notification',
        sortable: true,
        cellTemplate: this.titleTemplate,
        width: '520px'
      },
      {
        field: 'isRead',
        header: 'Status',
        sortable: true,
        cellTemplate: this.statusTemplate,
        width: '120px'
      },
      {
        field: 'createdOn',
        header: 'Received',
        sortable: true,
        cellTemplate: this.dateTemplate,
        width: '190px'
      }
    ];
  }

  private loadUnreadCount(): void {
    this.notificationService
      .getUnreadCount()
      .subscribe({
        next: (res) => {
          this.unreadCount = res.count ?? 0;
        },
        error: (error) => {
          console.error(
            'Failed to load unread notification count:',
            error
          );

          this.unreadCount = 0;
        }
      });
  }

  load(): void {
    this.loading = true;
    this.notificationService.getMine(this.unreadOnly).subscribe({
      next: (res) => {
        this.notifications = res || [];
        this.loading = false;
      },
      error: () => {
        this.notifications = [];
        this.loading = false;
      },
    });
  }

  onUnreadOnlyChange(): void {
    this.load();
  }

  open(notification: IUserNotification): void {

    const navigate = (): void => {
      if (notification.linkUrl) {
        this.router.navigateByUrl(
          notification.linkUrl
        );
      }
    };

    if (notification.isRead) {
      navigate();
      return;
    }

    this.notificationService
      .markRead(notification.inAppNotificationId)
      .subscribe({
        next: () => {

          notification.isRead = true;
          notification.readOn =
            new Date().toISOString();

          this.unreadCount =
            Math.max(
              0,
              this.unreadCount - 1
            );

          /*
           * If we're displaying only unread
           * notifications, remove this row.
           */
          if (this.unreadOnly) {
            this.notifications =
              this.notifications.filter(
                n =>
                  n.inAppNotificationId !==
                  notification.inAppNotificationId
              );
          }

          navigate();
        },

        error: (error) => {

          console.error(
            'Failed to mark notification as read:',
            error
          );

          navigate();
        }
      });
  }

  markAllAsRead(): void {

    if (this.unreadCount === 0) {
      return;
    }

    this.notificationService
      .markAllRead()
      .subscribe({
        next: () => {

          const readOn =
            new Date().toISOString();

          this.unreadCount = 0;

          if (this.unreadOnly) {

            this.notifications = [];

          } else {

            this.notifications =
              this.notifications.map(
                notification => ({
                  ...notification,
                  isRead: true,
                  readOn
                })
              );

          }

          this.toaster.success(
            'All notifications marked as read'
          );
        },

        error: (error) => {

          console.error(
            'Failed to mark all notifications as read:',
            error
          );

        }
      });
  }

  typePillClass(type: string): string {

    switch (
    (type || '').toUpperCase()
    ) {

      case 'TEST_SUITE_APPROVED':
      case 'TEST_SUITE_ACTIVATED':
      case 'EXECUTION_COMPLETED':
      case 'RELEASE_ACTIVATED':
      case 'SCHEDULE_COMPLETED':
        return 'type-success';

      case 'TEST_SUITE_REJECTED':
      case 'TEST_SUITE_FAILED':
      case 'EXECUTION_FAILED':
      case 'SCHEDULE_FAILED':
        return 'type-error';

      case 'EXECUTION_STARTED':
      case 'SCHEDULE_CREATED':
      case 'RELEASE_CREATED':
      case 'ASSIGNMENT_CREATED':
      case 'ASSIGNMENT_UPDATED':
        return 'type-ready';

      default:
        return 'type-default';
    }
  }

  typeDisplayName(
    type: string
  ): string {

    return this.formatNotificationType(type);
  }

  private formatNotificationType(
    type: string
  ): string {

    if (!type) {
      return 'Notification';
    }

    return type
      .toLowerCase()
      .replace(/_/g, ' ')
      .replace(/\b\w/g, char =>
        char.toUpperCase()
      );
  }
}
