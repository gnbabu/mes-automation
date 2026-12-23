import { CommonModule } from '@angular/common';
import {
  Component,
  EventEmitter,
  Input,
  OnChanges,
  Output,
  SimpleChanges
} from '@angular/core';

import { FormsModule } from '@angular/forms';

import {
  INavigation,
  IRequiredTestDataPool,
  ITestDataPoolRecord,
  ITestDataPoolRecordPagedResult,
  ITestDataPoolRecordResetResult
} from '@interfaces';

import {
  CommonToasterService,
  TestDataManagementService,
  ConfirmService
} from '@services';

type PoolRecordValues = Record<string, string>;

@Component({
  selector: 'app-test-data-pool-grid',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule
  ],
  templateUrl: './test-data-pool-grid.component.html',
  styleUrl: './test-data-pool-grid.component.css'
})
export class TestDataPoolGridComponent implements OnChanges {

  @Input({ required: true })
  pool!: IRequiredTestDataPool;

  @Input({ required: true })
  testCaseAssignmentId!: number;

  @Input()
  readOnly = false;

  @Input()
  permission?: INavigation;

  @Output()
  recordsChanged = new EventEmitter<void>();

  records: ITestDataPoolRecord[] = [];

  loading = false;
  saving = false;

  error = '';

  search = '';

  pageNumber = 1;
  pageSize = 10;
  totalRecords = 0;

  resettingAll = false;

  resettingRecordId: number | null = null;

  editorOpen = false;

  editingRecord?: ITestDataPoolRecord;

  formValues: PoolRecordValues = {};

  private requestId = 0;

  constructor(
    private readonly service: TestDataManagementService,
    private readonly toaster: CommonToasterService,
    private readonly confirmService: ConfirmService
  ) { }

  ngOnChanges(changes: SimpleChanges): void {

    if (
      changes['pool'] ||
      changes['testCaseAssignmentId']
    ) {
      this.requestId++;
      this.records = [];
      this.totalRecords = 0;
      this.pageNumber = 1;
      this.search = '';
      this.editorOpen = false;
      this.editingRecord = undefined;

      this.loadRecords();
    }
  }

  get fields(): string[] {
    return this.pool?.fields ?? [];
  }

  get poolId(): number {
    return this.pool?.status?.testDataPoolId ?? 0;
  }

  get canReset(): boolean {
    return !this.readOnly &&
      !!this.permission?.canDelete;
  }

  async resetRecord(
    record: ITestDataPoolRecord
  ): Promise<void> {

    if (
      !this.canReset ||
      !this.poolId ||
      record.status === 'Available' ||
      !record.isActive ||
      this.resettingAll ||
      this.resettingRecordId !== null
    ) {
      return;
    }

    const confirmed = await this.confirmService.confirm(
      'Reset Pool Record?',
      `Reset '${record.recordKey}' to Available? ` +
      `This record may be selected for future test executions.`
    );

    if (!confirmed) {
      return;
    }

    const requestId = this.requestId;

    this.resettingRecordId =
      record.testDataPoolRecordId;

    this.service.resetPoolRecord(
      this.poolId,
      record.testDataPoolRecordId,
      this.testCaseAssignmentId
    ).subscribe({

      next: (result: ITestDataPoolRecordResetResult) => {

        this.resettingRecordId = null;

        if (requestId !== this.requestId) {
          return;
        }

        this.toaster.success(
          `${result.resetRecords} record(s) reset. ` +
          `${result.skippedRecords} skipped.`
        );

        this.loadRecords();

        this.recordsChanged.emit();
      },

      error: (error) => {

        this.resettingRecordId = null;

        if (requestId !== this.requestId) {
          return;
        }

        console.error(
          'Pool record reset failed:',
          error
        );

        this.toaster.error(
          error?.error?.message ||
          'Failed to reset pool record.'
        );
      }
    });
  }

  get totalPages(): number {
    return Math.max(
      1,
      Math.ceil(this.totalRecords / this.pageSize)
    );
  }

  get canCreate(): boolean {
    return !this.readOnly &&
      !!this.permission?.canCreate;
  }

  get canEdit(): boolean {
    return !this.readOnly &&
      !!this.permission?.canEdit;
  }

  get canDelete(): boolean {
    return !this.readOnly &&
      !!this.permission?.canDelete;
  }

  loadRecords(): void {

    if (!this.poolId || !this.testCaseAssignmentId) {
      return;
    }

    const currentRequest = ++this.requestId;

    this.loading = true;
    this.error = '';

    this.service.getPoolRecords(
      this.poolId,
      this.testCaseAssignmentId,
      this.pageNumber,
      this.pageSize,
      this.search
    ).subscribe({

      next: (result: ITestDataPoolRecordPagedResult) => {

        if (currentRequest !== this.requestId) {
          return;
        }

        this.loading = false;

        this.records = result.records ?? [];

        this.totalRecords = result.totalRecords ?? 0;
      },

      error: (error) => {

        if (currentRequest !== this.requestId) {
          return;
        }

        this.loading = false;

        this.error =
          error?.error?.message ||
          'Failed to load pool records.';
      }
    });
  }

  onSearch(): void {
    this.pageNumber = 1;
    this.loadRecords();
  }

  previousPage(): void {

    if (this.pageNumber <= 1) {
      return;
    }

    this.pageNumber--;
    this.loadRecords();
  }

  nextPage(): void {

    if (this.pageNumber >= this.totalPages) {
      return;
    }

    this.pageNumber++;
    this.loadRecords();
  }

  parseRecord(
    record: ITestDataPoolRecord
  ): PoolRecordValues {

    try {
      const values = JSON.parse(record.dataJson);

      if (
        !values ||
        typeof values !== 'object' ||
        Array.isArray(values)
      ) {
        return {};
      }

      const result: PoolRecordValues = {};

      for (const field of this.fields) {
        const value = values[field];

        result[field] =
          value === null || value === undefined
            ? ''
            : String(value);
      }

      return result;

    } catch {
      return {};
    }
  }

  getFieldValue(
    record: ITestDataPoolRecord,
    field: string
  ): string {

    return this.parseRecord(record)[field] ?? '';
  }

  addRecord(): void {

    if (!this.canCreate) {
      return;
    }

    this.editingRecord = undefined;

    this.formValues = {};

    for (const field of this.fields) {
      this.formValues[field] = '';
    }

    this.editorOpen = true;
  }

  editRecord(record: ITestDataPoolRecord): void {

    if (
      !this.canEdit ||
      record.status !== 'Available'
    ) {
      return;
    }

    this.editingRecord = record;

    this.formValues = this.parseRecord(record);

    this.editorOpen = true;
  }

  cancelEdit(): void {

    if (this.saving) {
      return;
    }

    this.editorOpen = false;
    this.editingRecord = undefined;
    this.formValues = {};
  }

  saveRecord(): void {

    if (this.saving) {
      return;
    }

    if (this.editingRecord) {
      if (!this.canEdit) {
        return;
      }
    } else if (!this.canCreate) {
      return;
    }

    const data: Record<string, string> = {};

    for (const field of this.fields) {

      const value = (this.formValues[field] ?? '').trim();

      if (!value) {
        this.toaster.warning(
          `${field} is required.`
        );
        return;
      }

      data[field] = value;
    }

    const request = {
      testCaseAssignmentId: this.testCaseAssignmentId,
      dataJson: JSON.stringify(data)
    };

    this.saving = true;

    const operation = this.editingRecord
      ? this.service.updatePoolRecord(
        this.poolId,
        this.editingRecord.testDataPoolRecordId,
        request
      )
      : this.service.createPoolRecord(
        this.poolId,
        request
      );

    operation.subscribe({

      next: () => {

        this.saving = false;
        this.editorOpen = false;
        this.editingRecord = undefined;

        this.toaster.success(
          'Pool record saved successfully.'
        );

        this.loadRecords();
        this.recordsChanged.emit();
      },

      error: (error) => {

        this.saving = false;

        this.toaster.error(
          error?.error?.message ||
          'Failed to save pool record.'
        );
      }
    });
  }

  async deleteRecord(
    record: ITestDataPoolRecord
  ): Promise<void> {

    if (
      !this.canDelete ||
      record.status !== 'Available' ||
      this.saving
    ) {
      return;
    }

    const confirmed = window.confirm(
      `Delete pool record '${record.recordKey}'?`
    );

    if (!confirmed) {
      return;
    }

    this.saving = true;

    this.service.deletePoolRecord(
      this.poolId,
      record.testDataPoolRecordId,
      this.testCaseAssignmentId
    ).subscribe({
      next: () => {
        this.saving = false;

        this.toaster.success(
          'Pool record deleted successfully.'
        );

        this.loadRecords();
        this.recordsChanged.emit();
      },

      error: (error) => {
        this.saving = false;

        this.toaster.error(
          error?.error?.message ||
          'Failed to delete pool record.'
        );
      }
    });
  }

  async resetAllRecords(): Promise<void> {

    if (
      !this.canReset ||
      !this.poolId ||
      this.resettingAll ||
      this.resettingRecordId !== null ||
      this.saving
    ) {
      return;
    }

    const poolName =
      this.pool.status?.poolName ||
      this.pool.poolCode;

    const confirmed = await this.confirmService.confirm(
      'Reset All Pool Records?',
      `Reset all eligible records in '${poolName}' ` +
      `to Available? Previously consumed records ` +
      `may become reusable. Active executions ` +
      `and deleted records will not be affected.`
    );

    if (!confirmed) {
      return;
    }

    const requestId = this.requestId;

    this.resettingAll = true;

    this.service.resetAllPoolRecords(
      this.poolId,
      this.testCaseAssignmentId
    ).subscribe({

      next: (result: ITestDataPoolRecordResetResult) => {

        this.resettingAll = false;

        if (requestId !== this.requestId) {
          return;
        }

        this.toaster.success(
          `${result.resetRecords} record(s) reset. ` +
          `${result.skippedRecords} skipped.`
        );

        this.loadRecords();

        this.recordsChanged.emit();
      },

      error: (error) => {

        this.resettingAll = false;

        if (requestId !== this.requestId) {
          return;
        }

        console.error(
          'Reset All Pool Records failed:',
          error
        );

        this.toaster.error(
          error?.error?.message ||
          'Failed to reset pool records.'
        );
      }
    });
  }

  trackByRecordId(
    index: number,
    record: ITestDataPoolRecord
  ): number {
    return record.testDataPoolRecordId;
  }
}