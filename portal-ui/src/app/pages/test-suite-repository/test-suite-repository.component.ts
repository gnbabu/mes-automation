import { CommonModule } from '@angular/common';
import {
  Component,
  OnInit,
  TemplateRef,
  ViewChild,
  ElementRef
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';

import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';
import { AppDropdownComponent } from 'app/core/components/app-dropdown/app-dropdown.component';
import { DataGridComponent } from 'app/core/components/data-grid/data-grid.component';
import { TestSuiteDetailsComponent } from './test-suite-details/test-suite-details.component';
import { AuthService } from '@services';

import {
  GridColumn,
  ITestSuiteModel,
  INavigation
} from '@interfaces';

import {
  CommonToasterService,
  TestSuiteService,
  NavigationService
} from '@services';

@Component({
  selector: 'app-test-suite-repository',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    BreadcrumbComponent,
    AppDropdownComponent,
    DataGridComponent,
    TestSuiteDetailsComponent
  ],
  templateUrl: './test-suite-repository.component.html',
  styleUrl: './test-suite-repository.component.css'
})
export class TestSuiteRepositoryComponent implements OnInit {

  @ViewChild('statusTemplate', { static: true })
  statusTemplate!: TemplateRef<any>;

  @ViewChild('extractionTemplate', { static: true })
  extractionTemplate!: TemplateRef<any>;

  @ViewChild('actionsTemplate', { static: true })
  actionsTemplate!: TemplateRef<any>;

  @ViewChild('testSuiteNameTemplate', { static: true })
  testSuiteNameTemplate!: TemplateRef<any>;

  @ViewChild('fileUpload')
  fileUpload!: ElementRef<HTMLInputElement>;

  columns: GridColumn[] = [];

  testsuites: ITestSuiteModel[] = [];

  loading = false;
  uploading = false;
  permission?: INavigation;

  selectedFile?: File;

  testSuiteName = '';
  version = '';
  releaseNotes = '';

  search = '';

  selectedTestSuite?: ITestSuiteModel;
  showTestSuiteDetails = false;

  statusFilter = 'All';

  statusOptions = [
    'All',
    'Pending',
    'Approved',
    'Extracting',
    'Extracted',
    'Validating',
    'Activating',
    'Activated',
    'Rejected',
    'Extraction Failed',
    'Validation Failed',
    'Processing Failed'
  ];

  identityTextAccessor = (x: string) => x;

  constructor(
    private testsuiteService: TestSuiteService,
    private toaster: CommonToasterService,
    private router: Router,
    private authService: AuthService,
    private navigationService: NavigationService
  ) { }

  ngOnInit(): void {

    this.permission =
      this.navigationService.getPermission(
        'TEST_SUITE_REPOSITORY'
      );

    this.setupColumns();
    this.loadTestSuites();
  }

  private setupColumns(): void {

    this.columns = [
      {
        field: 'testSuiteName',
        header: 'Test Suite Name',
        sortable: true,
        cellTemplate: this.testSuiteNameTemplate
      },
      {
        field: 'version',
        header: 'Version',
        sortable: true
      },
      {
        field: 'releaseNotes',
        header: 'Release Notes',
        sortable: true
      },
      {
        field: 'status',
        header: 'Status',
        sortable: true,
        cellTemplate: this.statusTemplate
      },
      {
        field: 'uploadedBy',
        header: 'Uploaded By',
        sortable: true
      },
      {
        field: 'uploadDate',
        header: 'Uploaded Date',
        sortable: true
      },
      {
        field: 'approvedBy',
        header: 'Approved By',
        sortable: true
      },
      {
        field: 'isExtracted',
        header: 'Extraction Status',
        cellTemplate: this.extractionTemplate
      },
      {
        field: 'testsuiteId',
        header: 'Actions',
        width: '250px',
        cellTemplate: this.actionsTemplate
      }
    ];
  }

  loadTestSuites(): void {

    this.loading = true;

    this.testsuiteService.getAll().subscribe({
      next: (res) => {
        this.testsuites = res || [];
        this.loading = false;
      },
      error: (err) => {
        this.loading = false;

        this.toaster.error(
          err?.error?.message ??
          err?.error ??
          'Failed to load testsuites.'
        );
      }
    });
  }

  onFileSelected(event: Event): void {

    const input = event.target as HTMLInputElement;

    if (!input.files?.length) {
      return;
    }

    this.selectedFile = input.files[0];
  }

  viewDetails(testsuite: ITestSuiteModel): void {

    if (!this.permission?.canView) {
      return;
    }

    this.selectedTestSuite = testsuite;
    this.showTestSuiteDetails = true;
  }

  closeDetails(): void {

    this.showTestSuiteDetails = false;
    this.selectedTestSuite = undefined;
  }

  editTestSuite(testsuite: ITestSuiteModel): void {

    if (!this.permission?.canEdit) {
      return;
    }

    this.selectedTestSuite = testsuite;

    this.testSuiteName = testsuite.testSuiteName;
    this.version = testsuite.version;
    this.releaseNotes = testsuite.releaseNotes ?? '';

    window.scrollTo({
      top: 0,
      behavior: 'smooth'
    });
  }

  deleteTestSuite(testsuite: ITestSuiteModel): void {

    if (!this.permission?.canDelete) {
      return;
    }

    const confirmed = confirm(
      `Are you sure you want to delete '${testsuite.testSuiteName}'?`
    );

    if (!confirmed) {
      return;
    }

    this.testsuiteService
      .delete(testsuite.testSuiteId)
      .subscribe({
        next: () => {
          this.testsuites =
            this.testsuites.filter(
              x => x.testSuiteId !== testsuite.testSuiteId
            );
          this.toaster.success(
            `${testsuite.testSuiteName} deleted successfully.`
          );
        },
        error: (err) => {
          this.toaster.error(
            err?.error?.message ??
            err?.error ??
            'Failed to delete testsuite.'
          );
        }
      });
  }

  uploadTestSuite(): void {

    if (!this.permission?.canCreate) {
      return;
    }

    const userGuid = this.authService.getLoggedInUserGuidNew();

    if (!userGuid) {
      this.toaster.error(
        'Unable to determine current user.'
      );
      return;
    }

    if (!this.selectedFile) {
      return;
    }

    if (!this.testSuiteName.trim()) {
      this.toaster.error('Test Suite name is required.');
      return;
    }

    if (!this.version.trim()) {
      this.toaster.error('Version is required.');
      return;
    }

    const formData = new FormData();

    formData.append(
      'File',
      this.selectedFile,
      this.selectedFile.name
    );

    formData.append(
      'TestSuiteName',
      this.testSuiteName
    );

    formData.append(
      'Version',
      this.version
    );

    formData.append(
      'ReleaseNotes',
      this.releaseNotes
    );

    formData.append(
      'UserGuid',
      userGuid
    );

  console.log('FormData Contents:');

  formData.forEach((value, key) => {
    console.log(key, value);
  });


    this.uploading = true;

    this.testsuiteService.upload(formData).subscribe({
      next: () => {

        this.uploading = false;

        this.selectedFile = undefined;
        this.fileUpload.nativeElement.value = '';

        this.testSuiteName = '';
        this.version = '';
        this.releaseNotes = '';

        this.toaster.success(
          'TestSuite uploaded successfully.'
        );

        this.loadTestSuites();
      },
      error: (err) => {

        this.uploading = false;

        this.toaster.error(
          err?.error?.message ??
          err?.error ??
          'Failed to upload testsuite.'
        );
      }
    });
  }



cancelEdit(): void {
  this.selectedTestSuite = undefined;
  this.testSuiteName = '';
  this.version = '';
  this.releaseNotes = '';
  this.selectedFile = undefined;
  if (this.fileUpload) {
    this.fileUpload.nativeElement.value = '';
  }
}

  updateReleaseNotes(): void {

    if (!this.permission?.canEdit) {
      return;
    }

    if (!this.selectedTestSuite) {
      return;
    }

    this.testsuiteService
      .updateReleaseNotes(
        this.selectedTestSuite.testSuiteId,
        this.releaseNotes
      )
      .subscribe({
        next: () => {

          this.toaster.success(
            'Release notes updated successfully.'
          );

          this.cancelEdit();

          this.loadTestSuites();
        },
        error: (err) => {

          this.toaster.error(
            err?.error?.message ??
            err?.error ??
            'Failed to update release notes.'
          );
        }
      });
  }

  get filteredTestSuites(): ITestSuiteModel[] {

    const term = this.search.trim().toLowerCase();

    return this.testsuites.filter(testsuite => {

      const matchesSearch =
        !term ||
        testsuite.testSuiteName?.toLowerCase().includes(term) ||
        testsuite.version?.toLowerCase().includes(term);

      const matchesStatus =
        this.statusFilter === 'All' ||
        testsuite.status === this.statusFilter;

      return matchesSearch && matchesStatus;
    });
  }

  getExtractionStatus(row: ITestSuiteModel): string {
    if (row.status === 'Rejected') {
      return 'Rejected';
    }
    if (row.status === 'Extraction Failed') {
      return 'Extraction Failed';
    }
    if (row.isExtracted) {
      return 'Extracted';
    }
    return 'Pending Extraction';
  }

  approve(testsuite: ITestSuiteModel): void {

    if (!this.permission?.canApprove) {
      return;
    }

    const userGuid = this.authService.getLoggedInUserGuidNew();

    if (!userGuid) {
      this.toaster.error(
        'Unable to determine current user.'
      );
      return;
    }

    this.testsuiteService
      .approve(testsuite.testSuiteId, userGuid)
      .subscribe({
        next: () => {

          testsuite.status = 'Approved';

          this.toaster.success(
            `${testsuite.testSuiteName} approved successfully.`
          );
        },
        error: (err) => {

          this.toaster.error(
            err?.error?.message ??
            err?.error ??
            'Failed to approve testsuite.'
          );
        }
      });
  }

  reject(testsuite: ITestSuiteModel): void {

    if (!this.permission?.canApprove) {
      return;
    }

    const userGuid = this.authService.getLoggedInUserGuidNew();

    if (!userGuid) {
      this.toaster.error(
        'Unable to determine current user.'
      );
      return;
    }

    this.testsuiteService
      .reject(testsuite.testSuiteId, userGuid)
      .subscribe({
        next: () => {

          testsuite.status = 'Rejected';

          this.toaster.success(
            `${testsuite.testSuiteName} rejected successfully.`
          );
        },
        error: (err) => {

          this.toaster.error(
            err?.error?.message ??
            err?.error ??
            'Failed to reject testsuite.'
          );
        }
      });
  }

  getStatusClass(status: string): string {

    switch (status) {

      case 'Pending':
        return 'status-pending';

      case 'Approved':
        return 'status-approved';

      case 'Extracting':
        return 'status-extracting';

      case 'Extracted':
        return 'status-extracted';

      case 'Rejected':
        return 'status-rejected';

      case 'Validating':
        return 'status-validating';

      case 'Activated':
        return 'status-activated';

      case 'Activating':
        return 'status-activating';

      case 'Extraction Failed':
      case 'Validation Failed':
      case 'Processing Failed':
        return 'status-failed';

      default:
        return 'status-default';
    }
  }

  getStatusIcon(status: string): string {

    switch (status) {

      case 'Pending':
        return 'bi bi-hourglass';

      case 'Approved':
        return 'bi bi-check-circle';

      case 'Extracting':
        return 'bi bi-box-arrow-down';

      case 'Validating':
        return 'bi bi-shield-check';

      case 'Activating':
        return 'bi bi-lightning-charge';

      case 'Activated':
        return 'bi bi-play-circle-fill';

      case 'Rejected':
        return 'bi bi-x-circle';

      case 'Extraction Failed':
      case 'Validation Failed':
      case 'Processing Failed':
        return 'bi bi-exclamation-triangle';

      default:
        return 'bi bi-circle';
    }
  }

  openTestSuiteHelp(): void {

    this.router.navigate(
      ['/help/user-guide'],
      {
        queryParams: {
          section: 'test-suite-repository'
        }
      }
    );
  }
}