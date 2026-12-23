import { CommonModule } from '@angular/common';

import {
  Component,
  EventEmitter,
  Input,
  Output
} from '@angular/core';

import {
  IExecutionHistoryDetails,
  IExecutionHistoryRun,
  IExecutionHistoryTestSuite,
  IExecutionHistoryTestCase
} from '@interfaces';

interface IExecutionFlowSuiteGroup {
  key: string;
  suite: IExecutionHistoryTestSuite | null;
  testCases: IExecutionHistoryTestCase[];
}

interface IExecutionFlowStepGroup {
  key: string;
  stepId: number | null;
  stepName: string;
  stepOrder: number | null;
  suites: IExecutionFlowSuiteGroup[];
}

@Component({
  selector: 'app-execution-flow',
  standalone: true,
  imports: [
    CommonModule
  ],
  templateUrl: './execution-flow.component.html',
  styleUrl: './execution-flow.component.css'
})
export class ExecutionFlowComponent {

  private _details: IExecutionHistoryDetails | null = null;

  @Input()
  set details(value: IExecutionHistoryDetails | null) {
    this._details = value;
    this.buildExecutionFlow();
  }

  get details(): IExecutionHistoryDetails | null {
    return this._details;
  }

  @Output()
  close = new EventEmitter<void>();

  @Output()
  testCaseSelected =
    new EventEmitter<IExecutionHistoryTestCase>();

  workflowSteps: IExecutionFlowStepGroup[] = [];

  standardSuites: IExecutionFlowSuiteGroup[] = [];

  hasWorkflow = false;

  get execution(): IExecutionHistoryRun | null {
    return this.details?.execution ?? null;
  }

  get isRelease(): boolean {
    return this.execution?.executionTypeId === 1;
  }

  get isTestSuite(): boolean {
    return this.execution?.executionTypeId === 2;
  }

  get totalTestCases(): number {
    return this.details?.testCases.length ?? 0;
  }

  get passedCount(): number {
    return this.details?.testCases.filter(
      x => x.executionStatus === 'Passed' ||
           x.executionStatus === 'Completed'
    ).length ?? 0;
  }

  get failedCount(): number {
    return this.details?.testCases.filter(
      x => x.executionStatus === 'Failed'
    ).length ?? 0;
  }

  get runningCount(): number {
    return this.details?.testCases.filter(
      x => x.executionStatus === 'InProgress' ||
           x.executionStatus === 'Running'
    ).length ?? 0;
  }

  private buildExecutionFlow(): void {

    this.workflowSteps = [];
    this.standardSuites = [];
    this.hasWorkflow = false;

    if (!this.details) {
      return;
    }

    const testCases = this.details.testCases ?? [];
    const suites = this.details.testSuites ?? [];

    const suiteLookup = new Map<
      number,
      IExecutionHistoryTestSuite
    >();

    suites.forEach(suite => {
      suiteLookup.set(
        suite.executionTestSuiteId,
        suite
      );
    });

    const workflowCases = testCases.filter(
      x => x.releaseWorkflowStepId != null
    );

    const standardCases = testCases.filter(
      x => x.releaseWorkflowStepId == null
    );

    this.hasWorkflow = workflowCases.length > 0;

    /*
     * Build workflow groups using the recorded
     * ReleaseWorkflowStepId on ExecutionTestCase.
     */
    if (this.hasWorkflow) {

      const stepMap = new Map<
        number,
        IExecutionHistoryTestCase[]
      >();

      workflowCases.forEach(testCase => {

        const stepId = testCase.releaseWorkflowStepId!;

        if (!stepMap.has(stepId)) {
          stepMap.set(stepId, []);
        }

        stepMap.get(stepId)!.push(testCase);
      });

      this.workflowSteps = Array.from(
        stepMap.entries()
      ).map(([stepId, cases]) => {

        const first = cases[0];

        return {
          key: `step-${stepId}`,
          stepId,
          stepName:
            first.workflowStepName ||
            `Workflow Step ${first.workflowStepOrder ?? stepId}`,
          stepOrder: first.workflowStepOrder,
          suites: this.groupBySuite(
            cases,
            suiteLookup
          )
        };
      });

      this.workflowSteps.sort(
        (a, b) =>
          (a.stepOrder ?? Number.MAX_SAFE_INTEGER) -
          (b.stepOrder ?? Number.MAX_SAFE_INTEGER)
      );
    }

    /*
     * Standard Test Suite / Release execution.
     *
     * Also preserves any non-workflow Test Cases
     * returned alongside workflow executions.
     */
    this.standardSuites = this.groupBySuite(
      standardCases,
      suiteLookup
    );
  }

  private groupBySuite(
    testCases: IExecutionHistoryTestCase[],
    suiteLookup: Map<number, IExecutionHistoryTestSuite>
  ): IExecutionFlowSuiteGroup[] {

    const groups = new Map<
      string,
      IExecutionFlowSuiteGroup
    >();

    testCases.forEach(testCase => {

      const suiteId = testCase.executionTestSuiteId;

      const key = suiteId != null
        ? `suite-${suiteId}`
        : 'unassigned';

      if (!groups.has(key)) {

        groups.set(key, {
          key,
          suite: suiteId != null
            ? suiteLookup.get(suiteId) ?? null
            : null,
          testCases: []
        });
      }

      groups.get(key)!.testCases.push(testCase);
    });

    return Array.from(groups.values());
  }

  getStatusClass(status?: string | null): string {

    switch ((status || '').toLowerCase()) {

      case 'passed':
      case 'completed':
        return 'status-passed';

      case 'failed':
        return 'status-failed';

      case 'inprogress':
      case 'running':
        return 'status-running';

      case 'queued':
        return 'status-queued';

      case 'cancelled':
        return 'status-cancelled';

      case 'skipped':
        return 'status-skipped';

      default:
        return 'status-default';
    }
  }

  getStatusText(status?: string | null): string {

    if (status === 'Completed') {
      return 'Passed';
    }

    if (status === 'InProgress') {
      return 'Running';
    }

    return status || 'Unknown';
  }

  getDuration(seconds?: number | null): string {

    if (seconds == null || !Number.isFinite(seconds)) {
      return '—';
    }

    if (seconds < 60) {
      return `${seconds.toFixed(2)} sec`;
    }

    const minutes = Math.floor(seconds / 60);
    const remaining = Math.round(seconds % 60);

    return `${minutes} min ${remaining} sec`;
  }

  selectTestCase(
    testCase: IExecutionHistoryTestCase
  ): void {

    this.testCaseSelected.emit(testCase);
  }

  closeDetails(): void {
    this.close.emit();
  }

  trackByTestCase(
    index: number,
    testCase: IExecutionHistoryTestCase
  ): number {
    return testCase.executionTestCaseId;
  }

  trackByStep(
    index: number,
    step: IExecutionFlowStepGroup
  ): string {
    return step.key;
  }

  trackBySuite(
    index: number,
    suite: IExecutionFlowSuiteGroup
  ): string {
    return suite.key;
  }
}