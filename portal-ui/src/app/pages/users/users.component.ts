import { Component, OnInit } from '@angular/core';
import { UserListComponent } from './user-list.component';
import { IUsers, IUserFilter, IUserStatus, IUserRole, IPriorityStatus, INavigation } from '@interfaces';
import { CommonModule } from '@angular/common';
import { Mappers } from '@mappers';
import { UsersService, NavigationService, AuthService } from '@services';
import { FormsModule } from '@angular/forms';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';
import { Router } from '@angular/router';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [
    UserListComponent,
    CommonModule,
    FormsModule,
    AppDropdownComponent,
    BreadcrumbComponent
  ],
  templateUrl: './users.component.html',
  styleUrl: './users.component.css',
})


export class UsersComponent implements OnInit {
  selectedUser: IUsers | null = null;
  filteredUsers: IUsers[] = [];
  statuses: IUserStatus[] = [];
  permission?: INavigation;
  roles: IUserRole[] = [];
  priorities: IPriorityStatus[] = [];
  currentUserId: string = '';
  filters: IUserFilter = {
    search: '',
    status: 0,
    role: '',
    priority: 0,
  };

  ngOnInit(): void {

    this.currentUserId =
      this.authService.getLoggedInUserGuid();

    this.permission =
      this.navigationService.getPermission(
        'USER_MANAGEMENT'
      );

    this.loadRoles();
    this.loadStatuses();
    this.loadPriorities();

    this.onFilterChange();
  }

  showForm = false;

  constructor(
    private usersService: UsersService,
    private router: Router,
    private navigationService: NavigationService,
    private authService: AuthService
  ) { }

  onAddUser() {

    if (!this.permission?.canCreate) {
      return;
    }

    this.router.navigate(['/users/new']);
  }

  onEditUser(user: IUsers) {

    if (!this.permission?.canEdit) {
      return;
    }

    this.router.navigate(['/users/edit', user.userId]);
  }

  onFormSaved() {
    this.showForm = false;
    this.selectedUser = null;
  }

  onDeleteUser(user: IUsers): void {

    if (!this.permission?.canDelete) {
      return;
    }

    if (!this.currentUserId) {
      return;
    }

    if (user.userId === this.currentUserId) {
      return;
    }

    const confirmed = confirm(
      `Are you sure you want to delete ${user.userName}?`
    );

    if (!confirmed) {
      return;
    }

    this.usersService.delete(user.userId).subscribe({

      next: () => {

        this.filteredUsers = this.filteredUsers.filter(
          x => x.userId !== user.userId
        );

      },

      error: (err) => {

        console.error(
          'Error deleting user:',
          err
        );

      }

    });

  }

  getStatusFilterLabel(): string {
    return this.statuses.find(
      x => x.statusId === this.filters.status
    )?.statusName ?? '';
  }

  loadPriorities(): void {
    this.usersService.getPriorityStatuses().subscribe({
      next: (data) => {
        this.priorities = [
          { priorityId: 0, priorityName: 'All Tiers' },
          ...data,
        ];
      }
    });
  }

  loadStatuses(): void {
    this.usersService.getUserStatuses().subscribe({
      next: (data) => {
        this.statuses = [
          { statusId: 0, statusName: 'All Status' },
          ...data,
        ];
      }
    });
  }

  loadRoles(): void {
    this.usersService.getUserRoles().subscribe({
      next: (data) => {
        this.roles = [
          { roleId: '', roleName: 'All Roles' },
          ...data,
        ];
      }
    });
  }

  getRoleFilterLabel(): string {
    return this.roles.find(
      x => x.roleId === this.filters.role
    )?.roleName ?? '';
  }

  getPriorityFilterLabel(): string {
    return this.priorities.find(
      x => x.priorityId === this.filters.priority
    )?.priorityName ?? '';
  }

  clearSearch(): void {
    this.filters.search = '';
    this.onFilterChange();
  }

  clearStatus(): void {
    this.filters.status = 0;
    this.onFilterChange();
  }

  clearRole(): void {
    this.filters.role = '';
    this.onFilterChange();
  }

  clearPriority(): void {
    this.filters.priority = 0;
    this.onFilterChange();
  }

  onCancel() {
    this.showForm = false;
    this.selectedUser = null;
  }

  openEnvironmentHelp(): void {
    // future wiki page, modal, PDF, etc.
    alert('Test Case Execution Panel');
  }

  onFilterChange() {
    const safeFilters: IUserFilter = this.filters ?? {
      search: '',
      status: 0,
      role: '',
      priority: 0,
    };

    this.usersService.getFilteredUsers(safeFilters).subscribe({
      next: (users) => {
        this.filteredUsers = users.map(Mappers.UserMapper.fromApiNew);
        this.showForm = false;
        this.selectedUser = null;
      },
      error: (err) => {
        console.error('Error fetching filtered users:', err);
      },
    });
  }

  get hasStatusFilter(): boolean {
    return (this.filters.status ?? 0) > 0;
  }

  get hasRoleFilter(): boolean {
    return !!this.filters.role;
  }

  get hasPriorityFilter(): boolean {
    return (this.filters.priority ?? 0) > 0;
  }
}
