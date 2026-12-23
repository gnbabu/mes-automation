import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';

import {
  IExecutionEnvironment,
  IExecutionHistoryEntity
} from '@interfaces';

@Component({
  selector: 'app-execution-summary',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './execution-summary.component.html',
  styleUrl: './execution-summary.component.css'
})
export class ExecutionSummaryComponent {

  @Input() executionType:
    'release' | 'testSuite' | 'testCase' = 'testCase';

  @Input() historyEntity: IExecutionHistoryEntity | null = null;

  @Input() environment: IExecutionEnvironment | null = null;

  @Input() testCaseAssignmentId?: number;

}