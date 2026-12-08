import {
  Component,
  EventEmitter,
  Input,
  OnInit,
  Output,
  TemplateRef,
  ViewChild,
} from '@angular/core';

import { CommonModule } from '@angular/common';

import {
  GridColumn,
  IUsers,
  INavigation,
} from '@interfaces';

import {
  UsersService,
  NavigationService,
} from '@services';

import {
  DataGridComponent
} from 'app/core/components/data-grid/data-grid.component';

@Component({
  selector: 'app-user-list',
  standalone: true,
  imports: [
    CommonModule,
    DataGridComponent
  ],
  templateUrl: './user-list.component.html',
  styleUrls: ['./user-list.component.css'],
})
export class UserListComponent implements OnInit {

  @Input()
  users: IUsers[] = [];

  @Output()
  editUser = new EventEmitter<IUsers>();

  columns: GridColumn[] = [];

  pageSize = 10;

  permission?: INavigation;


  @ViewChild('statusTemplate', { static: true })
  statusTemplate!: TemplateRef<any>;

  @ViewChild('activeStatusTemplate', { static: true })
  activeStatusTemplate!: TemplateRef<any>;

  @ViewChild('actionsTemplate', { static: true })
  actionsTemplate!: TemplateRef<any>;

  @ViewChild('priorityTemplate', { static: true })
  priorityTemplate!: TemplateRef<any>;

  @ViewChild('lastLoginTemplate', { static: true })
  lastLoginTemplate!: TemplateRef<any>;

  @ViewChild('loginTypeTemplate', { static: true })
  loginTypeTemplate!: TemplateRef<any>;

  @Input()
  currentUserId: string = '';

  @Output()
  deleteUser = new EventEmitter<IUsers>();


  constructor(
    private usersService: UsersService,
    private navigationService: NavigationService
  ) { }


  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'USER_MANAGEMENT'
      );

    this.initializeColumns();
  }

  deleteUserClicked(user: IUsers): void {

    if (!this.permission?.canDelete) {
      return;
    }

    if (!this.currentUserId) {
      return;
    }

    if (user.userId === this.currentUserId) {
      return;
    }

    this.deleteUser.emit(user);
  }


  private initializeColumns(): void {

    this.columns = [
      {
        field: 'userName',
        header: 'Username',
        sortable: true,
      },
      {
        field: 'fullName',
        header: 'Full Name',
        sortable: true,
      },
      {
        field: 'email',
        header: 'Email',
        sortable: true,
      },
      {
        field: 'roleName',
        header: 'Role',
        sortable: true,
      },
      {
        field: 'priorityName',
        header: 'Priority',
        sortable: true,
        cellTemplate: this.priorityTemplate,
      },
      {
        field: 'isSso',
        header: 'Login Type',
        sortable: true,
        cellTemplate: this.loginTypeTemplate,
      },
      {
        field: 'statusName',
        header: 'Status',
        sortable: true,
        cellTemplate: this.statusTemplate,
      },
      {
        field: 'isApproved',
        header: 'Account',
        sortable: true,
        cellTemplate: this.activeStatusTemplate,
      },
      {
        field: 'lastLoginDate',
        header: 'Last Login',
        sortable: true,
        cellTemplate: this.lastLoginTemplate,
      },
      {
        field: 'actions',
        header: 'Actions',
        sortable: false,
        cellTemplate: this.actionsTemplate,
      },
    ];
  }


  editUserClicked(user: IUsers): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.editUser.emit(user);
  }


  toggleActive(user: IUsers): void {

    if (!this.permission?.canEdit) {
      return;
    }

    const newStatus = !user.isApproved;

    if (user.userId === this.currentUserId && !newStatus) {
      return;
    }

    const request = {
      userId: user.userId,
      isApproved: newStatus
    };

    this.usersService.activate(request).subscribe({
      next: () => {
        user.isApproved = newStatus;
      },
      error: (err) => {
        console.error(
          'Error updating user active status:',
          err
        );
      }
    });
  }
}