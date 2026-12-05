import {
  AfterViewInit,
  Component,
  ElementRef,
  ViewChild
} from '@angular/core';

import { CommonModule } from '@angular/common';

import { ModalService } from '@services';


export interface RunNowContext {
  testCaseName?: string | null;
  testCaseId?: number | null;
  environmentName?: string | null;
  releaseName?: string | null;
  releaseVersion?: string | null;
}


@Component({
  selector: 'app-run-now-dialog',

  standalone: true,

  imports: [
    CommonModule
  ],

  styleUrl:
    './run-now-dialog.component.css',

  templateUrl:
    './run-now-dialog.component.html'
})
export class RunNowDialogComponent
  implements AfterViewInit {

  @ViewChild('runNowModal')
  modalElement!: ElementRef;


  browser: string = 'Chrome';


  context: RunNowContext | null = null;


  private callback:
    ((data: {
      browser: string;
    }) => void) | null = null;


  constructor(
    private modalService: ModalService
  ) {}


  ngAfterViewInit(): void {

    setTimeout(() => {

      this.modalService.register(
        'runNowModal',
        this.modalElement.nativeElement
      );

    });

  }


  open(
    context: RunNowContext,

    cb: (data: {
      browser: string;
    }) => void
  ): void {

    this.context = context;

    this.browser = 'Chrome';

    this.callback = cb;

    this.modalService.open(
      'runNowModal'
    );
  }


  close(): void {

    this.modalService.close(
      'runNowModal'
    );

  }


  selectBrowser(
    browser: string
  ): void {

    this.browser = browser;

  }


  getReleaseDisplay(): string {

    if (!this.context) {
      return '';
    }

    const releaseName =
      this.context.releaseName ?? '';

    const releaseVersion =
      this.context.releaseVersion
        ? ` v${this.context.releaseVersion}`
        : '';

    return `${releaseName}${releaseVersion}`.trim();

  }


  submit(): void {

    if (!this.browser) {
      return;
    }

    if (this.callback) {

      this.callback({
        browser: this.browser
      });

    }

    this.close();

  }
}