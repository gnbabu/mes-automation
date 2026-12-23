import { CommonModule } from '@angular/common';

import {
  Component,
  Input,
  OnChanges,
  OnDestroy,
  SimpleChanges
} from '@angular/core';

import { TestCaseExecutionService } from '@services';
import { IExecutionVideo } from '@interfaces';

@Component({
  selector: 'app-execution-video-player',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './execution-video-player.component.html',
  styleUrl: './execution-video-player.component.css'
})
export class ExecutionVideoPlayerComponent
  implements OnChanges, OnDestroy {

  @Input() executionId: number | null = null;

  executionVideos: IExecutionVideo[] = [];

  selectedVideo: IExecutionVideo | null = null;

  selectedVideoUrl: string | null = null;

  isLoadingVideos = false;

  isLoadingVideo = false;

  videoLoadFailed = false;

  private videoListRequestId = 0;

  private videoBlobRequestId = 0;

  constructor(
    private testCaseExecutionService: TestCaseExecutionService
  ) {}

  ngOnChanges(changes: SimpleChanges): void {

    if (changes['executionId']) {

      this.clearVideoState();

      if (this.executionId && this.executionId > 0) {
        this.loadExecutionVideos();
      }

    }
  }

  ngOnDestroy(): void {
    this.clearVideoState();
  }

  loadExecutionVideos(): void {

    if (!this.executionId) {
      return;
    }

    const executionId = this.executionId;
    const requestId = ++this.videoListRequestId;

    this.isLoadingVideos = true;
    this.videoLoadFailed = false;
    this.executionVideos = [];

    this.testCaseExecutionService
      .getExecutionVideos(executionId)
      .subscribe({

        next: (videos) => {

          if (
            requestId !== this.videoListRequestId ||
            this.executionId !== executionId
          ) {
            return;
          }

          this.executionVideos = videos ?? [];

          this.isLoadingVideos = false;
        },

        error: (error) => {

          if (
            requestId !== this.videoListRequestId ||
            this.executionId !== executionId
          ) {
            return;
          }

          console.error(
            'Failed to load execution videos:',
            error
          );

          this.isLoadingVideos = false;
          this.videoLoadFailed = true;
        }
      });
  }

  viewExecutionVideo(video: IExecutionVideo): void {

    this.clearVideoUrl();

    this.selectedVideo = video;
    this.isLoadingVideo = true;

    const requestId = ++this.videoBlobRequestId;

    this.testCaseExecutionService
      .getExecutionVideo(video.executionVideoId)
      .subscribe({

        next: (blob) => {

          if (
            requestId !== this.videoBlobRequestId ||
            this.selectedVideo?.executionVideoId !==
              video.executionVideoId
          ) {
            return;
          }

          this.selectedVideoUrl = URL.createObjectURL(blob);

          this.isLoadingVideo = false;
        },

        error: (error) => {

          if (
            requestId !== this.videoBlobRequestId
          ) {
            return;
          }

          console.error(
            'Failed to load execution video:',
            error
          );

          this.isLoadingVideo = false;
        }
      });
  }

  private clearVideoUrl(): void {

    if (this.selectedVideoUrl) {
      URL.revokeObjectURL(this.selectedVideoUrl);
      this.selectedVideoUrl = null;
    }
  }

  private clearVideoState(): void {

    this.videoListRequestId++;
    this.videoBlobRequestId++;

    this.clearVideoUrl();

    this.executionVideos = [];
    this.selectedVideo = null;

    this.isLoadingVideos = false;
    this.isLoadingVideo = false;
    this.videoLoadFailed = false;
  }
}