import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';

import { IExecutionHistoryStats } from '@interfaces';

@Component({
  selector: 'app-execution-statistics',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './execution-statistics.component.html',
  styleUrl: './execution-statistics.component.css'
})
export class ExecutionStatisticsComponent {

  @Input() executionStats: IExecutionHistoryStats = {
    totalRuns: 0,
    passed: 0,
    failed: 0,
    running: 0
  };

}