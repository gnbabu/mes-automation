import { Component, Input, Output, EventEmitter, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, NgForm } from '@angular/forms';
import {
  IPriorityStatus,
  ITimeZone,
  IUsers,
  IUserRole,
  IUserStatus,
  INavigation
} from '@interfaces';
import { Mappers } from '@mappers';
import { CommonToasterService, UsersService, AuthService, NavigationService } from '@services';
import { ActivatedRoute, Router } from '@angular/router';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';
import {
  AppMultiselectDropdownComponent
} from 'app/core/components/app-multiselect-dropdown/app-multiselect-dropdown.component';

@Component({
  selector: 'app-add-edit-user',
  standalone: true,
  imports: [CommonModule, FormsModule, AppDropdownComponent, BreadcrumbComponent, AppMultiselectDropdownComponent],
  templateUrl: './add-edit-user.component.html',
  styleUrl: './add-edit-user.component.css',
})
export class AddEditUserComponent implements OnInit {
  @Input() users: IUsers = Mappers.UserMapper.emptyNew();
  @Output() saved = new EventEmitter<void>();
  @Output() cancelled = new EventEmitter<void>();

  permission?: INavigation;
  profileFile?: File;
  profilePreviewUrl?: string;
  roles: IUserRole[] = [];
  timeZones: ITimeZone[] = [];
  statuses: IUserStatus[] = [];
  priorities: IPriorityStatus[] = [];
  photoDocumentId?: number;
  photoUrl?: string;

  // Time Zone / Status - the originals used a plain `[value]="tz.timeZoneId"` (always
  // string-coerced), not `[ngValue]`, even though IUser.timeZone/.status are typed
  // `number` - deliberately preserved exactly via a string-returning bindValue rather
  // than "fixed" to a real number, per explicit instruction.
  timeZoneNumberBindValue = (tz: ITimeZone) => tz.timeZoneId;
  statusStringBindValue = (s: IUserStatus) => String(s.statusId);

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private usersService: UsersService,
    private toaster: CommonToasterService,
    private authService: AuthService,
    private navigationService: NavigationService
  ) { }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'USER_MANAGEMENT'
      );

    const id =
      this.route.snapshot.paramMap.get('id');

    const isEdit =
      !!id;

    const hasPermission =
      isEdit
        ? this.permission?.canEdit
        : this.permission?.canCreate;

    if (!hasPermission) {

      this.toaster.error(
        'You do not have permission to access this page.'
      );

      this.router.navigate([
        '/users'
      ]);

      return;
    }

    this.loadUserRoles();
    this.loadTimeZones();
    this.loadUserStatuses();
    this.loadPriorityStatuses();

    if (id) {
      this.loadUser(id);
    } else {
      this.users =
        Mappers.UserMapper.emptyNew();
    }
  }


  private loadUser(id: string): void {

    this.usersService.getUserByIdNew(id).subscribe({
      next: (users) => {

        this.users = users;

        this.users.roleIds =
          users.roleIds ?? [];

        if (users.userId) {
          this.loadPhoto(users.userId);
        }
      },

      error: (err) => {

        console.error(
          'Error loading user:',
          err
        );

        this.toaster.error(
          'Failed to load user'
        );
      }
    });
  }

  loadUserRoles(): void {
    this.usersService.getUserRoles().subscribe({
      next: (data) => (this.roles = data),
      error: (err) => console.error('Error loading roles:', err),
    });
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Test Case Execution Panel');
  }


  loadTimeZones(): void {
    this.usersService.getTimeZones().subscribe({
      next: (data) => (this.timeZones = data),
      error: (err) => console.error('Error loading time zones:', err),
    });
  }

  loadUserStatuses(): void {
    this.usersService.getUserStatuses().subscribe({
      next: (data) => (this.statuses = data),
      error: (err) => console.error('Error loading statuses:', err),
    });
  }

  loadPriorityStatuses(): void {
    this.usersService.getPriorityStatuses().subscribe({
      next: (data) => (this.priorities = data),
      error: (err) => console.error('Error loading priorities:', err),
    });
  }

  private loadPhoto(userId: string): void {

    this.usersService
      .getUserPhotoNew(userId)
      .subscribe({

        next: (blob) => {

          if (!blob || blob.size === 0) {

            this.photoUrl =
              'assets/images/default-user.png';

            return;
          }

          this.photoUrl =
            URL.createObjectURL(blob);
        },

        error: (err) => {

          console.error(
            'Error loading user photo:',
            err
          );

          this.photoUrl =
            'assets/images/default-user.png';
        }
      });
  }

  formatPhoneNumber(event: Event): void {

    const input =
      event.target as HTMLInputElement;

    let digits =
      input.value.replace(/\D/g, '');

    digits =
      digits.substring(0, 10);

    let formatted = digits;

    if (digits.length > 6) {

      formatted =
        `${digits.substring(0, 3)}-` +
        `${digits.substring(3, 6)}-` +
        `${digits.substring(6, 10)}`;

    } else if (digits.length > 3) {

      formatted =
        `${digits.substring(0, 3)}-` +
        `${digits.substring(3, 6)}`;
    }

    this.users.phoneNumber = formatted;

    input.value = formatted;
  }


  onFileChange(event: Event): void {

    if (!this.canModifyUser) {
      return;
    }

    const input =
      event.target as HTMLInputElement;

    const file =
      input.files?.[0];

    if (!file) {
      return;
    }

    this.usersService
      .uploadPhoto(file)
      .subscribe({

        next: (response) => {

          this.users.photoDocumentId =
            response.documentId;

          this.usersService
            .getPhotoByDocumentId(response.documentId)
            .subscribe({
              next: (blob) => {

                this.photoUrl =
                  URL.createObjectURL(blob);
              }
            });

          this.toaster.success(
            'Photo uploaded successfully'
          );
        },

        error: (err) => {

          console.error(err);

          this.toaster.error(
            'Photo upload failed'
          );
        }
      });
  }

  get canModifyUser(): boolean {

    return this.users.userId
      ? !!this.permission?.canEdit
      : !!this.permission?.canCreate;
  }

  onSubmit(form: NgForm) {
    const isNewUser =
      !this.users.userId;

    const hasPermission =
      isNewUser
        ? this.permission?.canCreate
        : this.permission?.canEdit;

    if (!hasPermission) {
      return;
    }

    if (!form.valid) {
      return;
    }

    if (isNewUser) {
      this.users.createdBy =
        this.authService.getLoggedInUserGuid();
    } else {
      this.users.lastModifiedBy =
        this.authService.getLoggedInUserGuid();
    }

    const save$ = isNewUser
      ? this.usersService.create(this.users)
      : this.usersService.update(this.users);

    save$.subscribe({
      next: () => {
        this.toaster.success(
          `User ${isNewUser ? 'created' : 'updated'} successfully`,
        );
        this.router.navigate(['/users']);
      },
      error: (err) => {

        if (err.status === 400) {
          this.toaster.error(err.error);
          return;
        }

        this.toaster.error(
          `Failed to ${isNewUser ? 'create' : 'update'} user`
        );
      }
    });
  }

  onCancel(): void {
    this.router.navigate(['/users']);
  }

  getPhotoUrl(photo?: string): string {
    if (!photo) {
      return 'assets/images/default-user.png';
    }

    return photo.startsWith('data:image')
      ? photo
      : `data:image/png;base64,${photo}`;
  }
}
