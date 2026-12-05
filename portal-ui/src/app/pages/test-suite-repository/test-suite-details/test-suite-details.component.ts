import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';

import { ITestSuiteModel } from '@interfaces';

@Component({
  selector: 'app-test-suite-details',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './test-suite-details.component.html',
  styleUrl: './test-suite-details.component.css'
})
export class TestSuiteDetailsComponent {

  @Input()
  testsuite!: ITestSuiteModel;

  getStatusClass(status: string): string {

    switch ((status || '').toLowerCase()) {

      case 'approved':
        return 'status-approved';

      case 'pending':
        return 'status-pending';

      case 'rejected':
        return 'status-rejected';

      case 'extracted':
        return 'status-extracted';

      default:
        return '';
    }
  }
}