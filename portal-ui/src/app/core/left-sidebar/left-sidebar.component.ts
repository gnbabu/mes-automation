import {
  Component,
  ElementRef,
  EventEmitter,
  HostListener,
  Input,
  OnDestroy,
  OnInit,
  Output,
  Signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, RouterModule } from '@angular/router';
import { AuthService, NotificationService, NavigationService, UsersService } from '@services';
import { IUsers, IUserNotification, INavigation } from '@interfaces';
import { environment } from 'environments/environment';
import { pairBadgeTextColor } from 'app/core/utils/badge-class.util';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-left-sidebar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterModule],
  templateUrl: './left-sidebar.component.html',
  styleUrl: './left-sidebar.component.css',
})
export class LeftSidebarComponent implements OnInit, OnDestroy {
  @Output() toggle = new EventEmitter<void>();
  @Input() isCollapsed = false;
  @Input() isMobileOpen = false;
  @Output() navigate = new EventEmitter<void>();
  user: IUsers | null;
  private userSub?: Subscription;
  navigationItems: INavigation[] = [];

  unreadCount = 0;
  isNotificationPanelOpen = false;
  recentNotifications: IUserNotification[] = [];
  private readonly UNREAD_POLL_INTERVAL_MS = 30000;
  private unreadPollTimer?: ReturnType<typeof setInterval>;
  profilePhotoUrl?: string;

  constructor(
    private authService: AuthService,
    private usersService: UsersService,
    private notificationService: NotificationService,
    private navigationService: NavigationService,
    private router: Router,
    private elementRef: ElementRef,
  ) {
    this.user = this.authService.getLoggedInUser();
  }

  ngOnInit(): void {
    this.userSub = this.authService.currentUser$.subscribe((user) => {
      this.user = user;

      if (user?.userId) {
        this.loadProfilePhoto(
          user.userId);
      }
    });
    this.loadNavigation();
    this.refreshUnreadCount();
    this.unreadPollTimer = setInterval(
      () => this.refreshUnreadCount(),
      this.UNREAD_POLL_INTERVAL_MS,
    );
  }

  ngOnDestroy(): void {
    this.userSub?.unsubscribe();
    if (this.unreadPollTimer) clearInterval(this.unreadPollTimer);
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (
      this.isNotificationPanelOpen &&
      !this.elementRef.nativeElement.contains(event.target)
    ) {
      this.isNotificationPanelOpen = false;
    }
  }

  refreshUnreadCount(): void {
    this.notificationService.getUnreadCount().subscribe((res) => {
      this.unreadCount = res.count;
    });
  }



  private loadProfilePhoto(
    userId: string
  ): void {

    this.usersService
      .getUserPhotoNew(userId)
      .subscribe({
        next: (blob) => {

          this.profilePhotoUrl =
            URL.createObjectURL(blob);

        },
        error: () => {

          this.profilePhotoUrl =
            undefined;

        }
      });
  }

  loadNavigation(): void {
    this.navigationService
      .getNavigation()
      .subscribe({
        next: (response) => {
          this.navigationItems = response;
        }
      });
  }

  hasNavigation(
    code: string
  ): boolean {

    return this.navigationItems.some(
      x =>
        x.navigationCode === code &&
        x.canView
    );
  }

  toggleNotificationPanel(
    event: MouseEvent
  ): void {

    event.preventDefault();
    event.stopPropagation();

    this.isNotificationPanelOpen =
      !this.isNotificationPanelOpen;

    if (!this.isNotificationPanelOpen) {
      return;
    }

    this.notificationService
      .getMine()
      .subscribe({
        next: notifications => {

          this.recentNotifications =
            (notifications ?? [])
              .slice(0, 10);
        },

        error: error => {

          console.error(
            'Failed to load notifications:',
            error
          );

          this.recentNotifications = [];
        }
      });
  }

  onNotificationClick(notification: IUserNotification): void {
    this.isNotificationPanelOpen = false;
    if (!notification.isRead) {
      this.notificationService
        .markRead(notification.inAppNotificationId)
        .subscribe(() => {
          this.refreshUnreadCount();
        });
    }
    if (notification.linkUrl) {
      this.router.navigateByUrl(notification.linkUrl);
    }
  }

  markAllAsRead(event: Event): void {
    event.stopPropagation();
    this.notificationService.markAllRead().subscribe(() => {
      this.recentNotifications = this.recentNotifications.map((n) => ({
        ...n,
        isRead: true,
      }));
      this.unreadCount = 0;
    });
  }

  viewAllNotifications(
    event: MouseEvent
  ): void {

    event.preventDefault();
    event.stopPropagation();

    this.isNotificationPanelOpen = false;

    this.router.navigate(
      ['/notifications']
    );
  }

  logout() {
    this.authService.logout();
  }

  getProfilePhotoUrl(): string {
    return (
      this.profilePhotoUrl ||
      'assets/images/default-user.png'
    );
  }

  environmentDisplayName = environment.displayName;

  get environmentBadgeClass(): string {
    switch (environment.environmentName.toLowerCase()) {
      case 'development':
        return 'env-dev';

      case 'production':
        return 'env-prod';

      case 'qa':
        return 'env-qa';

      case 'uat':
        return 'env-uat';

      default:
        return 'env-default';
    }
  }

  get environmentShortName(): string {
    const env = environment.environmentName?.trim().toLowerCase();

    switch (env) {
      case 'development':
        return 'DEV';

      case 'qa':
        return 'QA';

      case 'uat':
        return 'UAT';

      case 'production':
        return 'PROD';

      default:
        return 'ENV';
    }
  }

  get environmentSidebarClass(): string {
    switch (environment.environmentName.toLowerCase()) {
      case 'development':
        return 'sidebar-dev';

      case 'production':
        return 'sidebar-prod';

      case 'qa':
        return 'sidebar-qa';

      case 'uat':
        return 'sidebar-uat';

      default:
        return 'sidebar-default';
    }
  }

}
