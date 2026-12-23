import { CommonModule } from '@angular/common';

import {
  Component,
  EventEmitter,
  Input,
  Output,
  TemplateRef,
  ViewChild,
  OnInit,
  OnDestroy
} from '@angular/core';

import {
  GridColumn,
  IExecutionHistoryStepLog,
  IExecutionHistoryScreenshot,
  ITestCaseExecutionDetails,
  ITestScreenshot
} from '@interfaces';

import { forkJoin, of, Subscription } from 'rxjs';
import { catchError, map } from 'rxjs/operators';

import { TestCaseExecutionService } from '@services';

import { DataGridComponent } from
  'app/core/components/data-grid/data-grid.component';

import { TestScreenshotGalleryComponent } from
  '../test-screenshot-gallery/test-screenshot-gallery.component';

import { ExecutionVideoPlayerComponent } from
  '../execution-video-player/execution-video-player.component';

type ExecutionDetailsTab =
  | 'stepLogs'
  | 'screenshots'
  | 'videos'
  | 'runInformation';


@Component({
  selector: 'app-execution-details',
  standalone: true,
  imports: [
    CommonModule,
    DataGridComponent,
    TestScreenshotGalleryComponent,
    ExecutionVideoPlayerComponent
  ],
  templateUrl: './execution-details.component.html',
  styleUrl: './execution-details.component.css'
})
export class ExecutionDetailsComponent
  implements OnInit, OnDestroy {

  @Input() executionId: number | null = null;

  @Input() executionVideoCount = 0;

  @Input() selectedExecutionDetails:
    ITestCaseExecutionDetails | null = null;

  @Output() close = new EventEmitter<void>();

  @ViewChild('executionStatusTemplate', { static: true })
  executionStatusTemplate!: TemplateRef<any>;

  @ViewChild('stepScreenshotTemplate', { static: true })
  stepScreenshotTemplate!: TemplateRef<any>;

  @ViewChild(TestScreenshotGalleryComponent)
  screenshotGallery?: TestScreenshotGalleryComponent;

  activeDetailsTab: ExecutionDetailsTab = 'stepLogs';

  stepLogColumns: GridColumn[] = [];

  galleryScreenshots: ITestScreenshot[] = [];

  isLoadingScreenshots = false;

  screenshotsLoadFailed = false;

  private screenshotsLoaded = false;

  private screenshotSubscription?: Subscription;

  private objectUrls: string[] = [];

  constructor(
    private testCaseExecutionService: TestCaseExecutionService
  ) {}

  ngOnInit(): void {
    this.setupStepLogColumns();
  }

  ngOnDestroy(): void {
    this.screenshotSubscription?.unsubscribe();
    this.revokeObjectUrls();
  }

  // ======================================================
  // TABS
  // ======================================================

  setDetailsTab(tab: ExecutionDetailsTab): void {

    this.activeDetailsTab = tab;

    if (tab === 'screenshots') {
      this.loadScreenshots();
    }
  }

  closeDetails(): void {
    this.close.emit();
  }

  // ======================================================
  // SCREENSHOT LOADING
  // ======================================================

  private loadScreenshots(): void {

    if (
      this.screenshotsLoaded ||
      this.isLoadingScreenshots ||
      !this.selectedExecutionDetails
    ) {
      return;
    }

    const screenshots =
      this.selectedExecutionDetails.screenshots ?? [];

    if (screenshots.length === 0) {
      this.screenshotsLoaded = true;
      return;
    }

    this.isLoadingScreenshots = true;
    this.screenshotsLoadFailed = false;

    const requests = screenshots.map(
      screenshot =>
        this.testCaseExecutionService
          .getExecutionScreenshot(
            screenshot.executionScreenshotId
          )
          .pipe(
            map(blob => ({
              screenshot,
              blob
            })),
            catchError(error => {
              console.error(
                'Failed to load screenshot:',
                screenshot.executionScreenshotId,
                error
              );

              return of({
                screenshot,
                blob: null
              });
            })
          )
    );

    this.screenshotSubscription = forkJoin(requests)
      .subscribe({

        next: results => {

          this.revokeObjectUrls();

          this.galleryScreenshots = results
            .filter(result => result.blob !== null)
            .map(result => {

              const screenshot =
                result.screenshot;

              const blob =
                result.blob!;

              const objectUrl =
                URL.createObjectURL(blob);

              this.objectUrls.push(objectUrl);

              return {
                id: screenshot.executionScreenshotId,
                queueId: String(
                  this.executionId ?? ''
                ),
                className: '',
                methodName: '',
                caption:
                  screenshot.stepDescription ||
                  screenshot.fileName,
                screenshot: objectUrl,
                takenAt:
                  screenshot.capturedAt ||
                  new Date().toISOString()
              } satisfies ITestScreenshot;
            });

          this.screenshotsLoaded = true;
          this.isLoadingScreenshots = false;

          this.screenshotsLoadFailed =
            this.galleryScreenshots.length === 0;
        },

        error: error => {

          console.error(
            'Failed to load execution screenshots:',
            error
          );

          this.isLoadingScreenshots = false;
          this.screenshotsLoadFailed = true;
        }
      });
  }

  // ======================================================
  // SCREENSHOT GALLERY
  // ======================================================

  openScreenshotGallery(index: number): void {

    if (
      this.galleryScreenshots.length === 0 ||
      !this.screenshotGallery
    ) {
      return;
    }

    this.screenshotGallery.open();

    this.screenshotGallery.select(index);
  }

  viewStepScreenshot(
    stepLog: IExecutionHistoryStepLog
  ): void {

    const screenshotId =
      stepLog.screenshotId;

    if (!screenshotId) {
      return;
    }

    /*
     * Ensure screenshots have been loaded before
     * opening the gallery.
     */
    if (!this.screenshotsLoaded) {

      this.setDetailsTab('screenshots');

      return;
    }

    const index =
      this.galleryScreenshots.findIndex(
        screenshot =>
          screenshot.id === screenshotId
      );

    if (index >= 0) {
      this.openScreenshotGallery(index);
    }
  }

  private revokeObjectUrls(): void {

    this.objectUrls.forEach(
      url => URL.revokeObjectURL(url)
    );

    this.objectUrls = [];
  }

  // ======================================================
  // STATUS
  // ======================================================

  getExecutionStatusText(
    status?: string | null
  ): string {

    return status === 'InProgress'
      ? 'Running'
      : status || 'Unknown';
  }

  getExecutionStatusClass(
    status?: string | null
  ): string {

    switch ((status || '').toLowerCase()) {

      case 'passed':
      case 'completed':
        return 'execution-status-passed';

      case 'failed':
        return 'execution-status-failed';

      case 'inprogress':
      case 'running':
        return 'execution-status-running';

      case 'queued':
        return 'execution-status-queued';

      case 'scheduled':
        return 'execution-status-scheduled';

      case 'cancelled':
        return 'execution-status-cancelled';

      case 'skipped':
        return 'execution-status-skipped';

      case 'inconclusive':
        return 'execution-status-inconclusive';

      default:
        return 'execution-status-default';
    }
  }

  // ======================================================
  // STEP LOG GRID
  // ======================================================

  private setupStepLogColumns(): void {

    this.stepLogColumns = [
      {
        field: 'stepNumber',
        header: 'Step',
        sortable: false,
        width: '90px'
      },
      {
        field: 'description',
        header: 'Description',
        sortable: false
      },
      {
        field: 'durationDisplay',
        header: 'Duration',
        sortable: false,
        width: '140px'
      },
      {
        field: 'executionStatus',
        header: 'Result',
        sortable: false,
        cellTemplate: this.executionStatusTemplate,
        width: '150px'
      },
      {
        field: '',
        header: 'Screenshot',
        sortable: false,
        cellTemplate: this.stepScreenshotTemplate,
        width: '140px'
      }
    ];
  }
}