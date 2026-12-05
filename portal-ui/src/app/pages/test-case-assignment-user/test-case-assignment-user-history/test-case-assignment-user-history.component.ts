import { CommonModule } from '@angular/common';
import {
  Component,
  OnInit,
  TemplateRef,
  ViewChild
} from '@angular/core';
import {
  ActivatedRoute,
  Router
} from '@angular/router';
import {
  GridColumn,
  ITestCaseAssignmentHistory,
  INavigation
} from '@interfaces';
import {
  CommonToasterService,
  TestCaseAssignmentService,
  NavigationService
} from '@services';
import {
  BreadcrumbComponent
} from 'app/core/components/breadcrumb/breadcrumb.component';
import {
  DataGridComponent
} from 'app/core/components/data-grid/data-grid.component';

@Component({
  selector: 'app-test-case-assignment-user-history',
  standalone: true,
  imports: [
    CommonModule,
    BreadcrumbComponent,
    DataGridComponent
  ],
  templateUrl:
    './test-case-assignment-user-history.component.html',
  styleUrl:
    './test-case-assignment-user-history.component.css'
})
export class TestCaseAssignmentUserHistoryComponent
  implements OnInit {

  @ViewChild(
    'operationTemplate',
    { static: true }
  )
  operationTemplate!: TemplateRef<any>;

  @ViewChild(
    'assignmentStatusTemplate',
    { static: true }
  )
  assignmentStatusTemplate!: TemplateRef<any>;

  @ViewChild(
    'recordStatusTemplate',
    { static: true }
  )
  recordStatusTemplate!: TemplateRef<any>;

  testCaseAssignmentId:
    number | null = null;

  testCaseId:
    number | null = null;

  testCaseName = '';
  permission?: INavigation;

  environmentId:
    number | null = null;

  releaseId:
    number | null = null;

  environmentName = '';

  releaseName = '';

  historyColumns: GridColumn[] = [];

  assignmentHistory:
    ITestCaseAssignmentHistory[] = [];

  isLoading = false;

  constructor(
    private route:
      ActivatedRoute,

    private router:
      Router,

    private testCaseAssignmentService:
      TestCaseAssignmentService,

    private toaster:
      CommonToasterService,

    private navigationService:
      NavigationService
  ) { }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'TEST_CASE_ASSIGNMENT'
      );

    
    if (!this.permission?.canView) {

      this.toaster.error(
        'You do not have permission to view assignment history.'
      );

      this.router.navigate([
        '/test-case-assignment-user'
      ]);

      return;
    }  

    this.setupHistoryColumns();

    this.loadRouteParameters();
  }

  get isIndividualHistory(): boolean {

    return this.testCaseAssignmentId !== null;
  }

  private loadRouteParameters(): void {

    this.route
      .queryParamMap
      .subscribe(params => {

        this.environmentId =
          this.getPositiveNumber(
            params.get('environmentId')
          );

        this.releaseId =
          this.getPositiveNumber(
            params.get('releaseId')
          );

        this.testCaseAssignmentId =
          this.getPositiveNumber(
            params.get(
              'testCaseAssignmentId'
            )
          );

        this.testCaseId =
          this.getPositiveNumber(
            params.get('testCaseId')
          );

        this.environmentName =
          params.get(
            'environmentName'
          ) || '';

        this.releaseName =
          params.get(
            'releaseName'
          ) || '';

        this.testCaseName =
          params.get(
            'testCaseName'
          ) || '';

        this.loadAssignmentHistory();
      });
  }

  private getPositiveNumber(
    value: string | null
  ): number | null {

    if (!value) {
      return null;
    }

    const numberValue =
      Number(value);

    return (
      Number.isFinite(numberValue) &&
      numberValue > 0
    )
      ? numberValue
      : null;
  }

  private setupHistoryColumns(): void {

    this.historyColumns = [
      {
        field: 'dateOfAction',
        header: 'Action Date',
        sortable: true
      },
      {
        field: 'operationDisplay',
        header: 'Action',
        width: '120px',
        sortable: true,
        cellTemplate:
          this.operationTemplate
      },
      {
        field: 'testCaseId',
        header: 'Test Case ID',
        width: '130px',
        sortable: true
      },
      {
        field: 'testCaseName',
        header: 'Test Case',
        sortable: true
      },
      {
        field: 'assignedUserName',
        header: 'Assigned User',
        sortable: true
      },
      {
        field: 'assignmentStatusName',
        header: 'Status',
        width: '140px',
        sortable: true,
        cellTemplate:
          this.assignmentStatusTemplate
      },
      {
        field: 'changedByName',
        header: 'Changed By',
        sortable: true
      },
      {
        field: 'isActive',
        header: 'Record Status',
        width: '140px',
        sortable: true,
        cellTemplate:
          this.recordStatusTemplate
      }
    ];
  }

  private loadAssignmentHistory(): void {

    this.assignmentHistory = [];

    if (this.testCaseAssignmentId) {

      this.loadIndividualAssignmentHistory(
        this.testCaseAssignmentId
      );

      return;
    }

    if (
      !this.environmentId ||
      !this.releaseId
    ) {

      this.isLoading = false;

      this.toaster.error(
        'Environment and Release information is missing.'
      );

      return;
    }

    this.loadEnvironmentReleaseHistory(
      this.environmentId,
      this.releaseId
    );
  }

  private loadEnvironmentReleaseHistory(
    environmentId: number,
    releaseId: number
  ): void {

    this.isLoading = true;

    this.testCaseAssignmentService
      .getAssignmentHistoryByEnvironmentAndRelease(
        environmentId,
        releaseId
      )
      .subscribe({
        next: response => {

          this.assignmentHistory =
            response || [];

          this.isLoading = false;
        },

        error: error => {

          console.error(
            'Unable to load Release assignment history:',
            error
          );

          this.assignmentHistory = [];

          this.isLoading = false;

          this.toaster.error(
            this.getErrorMessage(
              error,
              'Unable to load assignment history for the selected Release.'
            )
          );
        }
      });
  }

  private loadIndividualAssignmentHistory(
    testCaseAssignmentId: number
  ): void {

    this.isLoading = true;

    this.testCaseAssignmentService
      .getAssignmentHistoryByAssignmentId(
        testCaseAssignmentId
      )
      .subscribe({
        next: response => {

          this.assignmentHistory =
            response || [];

          this.isLoading = false;
        },

        error: error => {

          console.error(
            'Unable to load individual assignment history:',
            error
          );

          this.assignmentHistory = [];

          this.isLoading = false;

          this.toaster.error(
            this.getErrorMessage(
              error,
              'Unable to load history for the selected assignment.'
            )
          );
        }
      });
  }

  private getErrorMessage(
    error: any,
    defaultMessage: string
  ): string {

    if (
      typeof error?.error ===
      'string'
    ) {
      return error.error;
    }

    return (
      error?.error?.message ||
      defaultMessage
    );
  }

  getOperationClass(
    operation?: string
  ): string {

    switch (
      (operation || '')
        .toUpperCase()
    ) {

      case 'I':
        return 'operation-created';

      case 'U':
        return 'operation-updated';

      case 'D':
        return 'operation-deleted';

      default:
        return 'operation-default';
    }
  }

  getAssignmentStatusClass(
    status?: string
  ): string {

    switch (
      (status || '')
        .toLowerCase()
        .replace(/\s+/g, '')
    ) {

      case 'assigned':
        return 'status-assigned';

      case 'removed':
      case 'unassigned':
        return 'status-unassigned';

      case 'queued':
      case 'scheduled':
        return 'status-queued';

      case 'inprogress':
        return 'status-progress';

      case 'passed':
        return 'status-passed';

      case 'failed':
        return 'status-failed';

      default:
        return 'status-default';
    }
  }

  goBack(): void {

    this.router.navigate(
      ['/test-case-assignment-user'],
      {
        queryParams: {
          environmentId:
            this.environmentId,

          releaseId:
            this.releaseId
        }
      }
    );
  }

  openEnvironmentHelp(): void {

    alert(
      'Test Case Assignment History'
    );
  }
}