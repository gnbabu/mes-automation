import { CommonModule } from '@angular/common';

import {
  Component,
  ElementRef,
  EventEmitter,
  forwardRef,
  HostBinding,
  HostListener,
  Input,
  OnChanges,
  Output,
  SimpleChanges,
  ViewChild
} from '@angular/core';

import {
  ControlValueAccessor,
  FormsModule,
  NG_VALUE_ACCESSOR
} from '@angular/forms';

@Component({
  selector: 'app-multiselect-dropdown',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule
  ],
  templateUrl: './app-multiselect-dropdown.component.html',
  styleUrls: ['./app-multiselect-dropdown.component.css'],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(
        () => AppMultiselectDropdownComponent
      ),
      multi: true
    }
  ]
})
export class AppMultiselectDropdownComponent
  implements ControlValueAccessor, OnChanges {

  /*
   * ==========================================================
   * INPUTS
   * ==========================================================
   */

  @Input()
  options: any[] = [];

  @Input()
  placeholder = 'Select...';

  @Input()
  textAccessor: string | ((option: any) => string) = 'name';

  @Input()
  bindValue: string | ((option: any) => any) | null = null;

  @Input()
  disabled = false;

  @Input()
  isInvalid = false;

  @Input()
  searchable = false;

  @Input()
  searchPlaceholder = 'Search...';

  @Input()
  pageSize = 0;

  @Input()
  noResultsText = 'No options found.';

  /*
   * ==========================================================
   * OUTPUTS
   * ==========================================================
   */

  @Output()
  selectionChange = new EventEmitter<any[]>();

  @Output()
  selectAllClicked = new EventEmitter<any[]>();

  @Output()
  clearAllClicked = new EventEmitter<void>();

  /*
   * ==========================================================
   * VIEW REFERENCES
   * ==========================================================
   */

  @ViewChild('searchInput')
  searchInput?: ElementRef<HTMLInputElement>;

  /*
   * ==========================================================
   * STATE
   * ==========================================================
   */

  selectedValues: any[] = [];

  isDisabled = false;

  isOpen = false;

  searchText = '';

  currentPage = 1;

  activeOptionIndex = -1;

  onChange: (value: any[]) => void = () => { };

  onTouched: () => void = () => { };

  constructor(
    private elementRef: ElementRef<HTMLElement>
  ) { }

  /*
   * ==========================================================
   * HOST BINDINGS
   * ==========================================================
   */

  @HostBinding('class.is-invalid')
  get isInvalidHostClass(): boolean {
    return this.isInvalid;
  }

  @HostBinding('class.dropdown-open')
  get isOpenHostClass(): boolean {
    return this.isOpen;
  }

  @HostBinding('class.dropdown-disabled')
  get isDisabledHostClass(): boolean {
    return this.isDropdownDisabled;
  }

  /*
   * ==========================================================
   * INPUT CHANGES
   * ==========================================================
   */

  ngOnChanges(changes: SimpleChanges): void {

    if (changes['options'] || changes['pageSize']) {
      this.currentPage = 1;
      this.ensureCurrentPageIsValid();
    }

    if (
      changes['disabled'] &&
      this.isDropdownDisabled
    ) {
      this.closeDropdown();
    }
  }

  /*
   * ==========================================================
   * CONTROL VALUE ACCESSOR
   * ==========================================================
   */

  writeValue(value: any[] | null): void {

    this.selectedValues = Array.isArray(value)
      ? value
      : [];
  }

  registerOnChange(
    fn: (value: any[]) => void
  ): void {
    this.onChange = fn;
  }

  registerOnTouched(
    fn: () => void
  ): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {

    this.isDisabled = isDisabled;

    if (isDisabled) {
      this.closeDropdown();
    }
  }

  /*
   * ==========================================================
   * OPEN / CLOSE
   * ==========================================================
   */

  get isDropdownDisabled(): boolean {
    return this.disabled || this.isDisabled;
  }

  toggleDropdown(): void {

    if (this.isDropdownDisabled) {
      return;
    }

    if (this.isOpen) {
      this.closeDropdown();
    } else {
      this.openDropdown();
    }
  }

  openDropdown(): void {

    if (this.isDropdownDisabled || this.isOpen) {
      return;
    }

    this.isOpen = true;

    this.currentPage = this.getSelectedOptionPage();

    this.activeOptionIndex = this.getInitialActiveIndex();

    if (this.searchable) {
      setTimeout(() => {
        this.searchInput?.nativeElement.focus();
      });
    }
  }

  closeDropdown(markAsTouched = true): void {

    if (!this.isOpen) {
      return;
    }

    this.isOpen = false;

    this.searchText = '';

    this.currentPage = 1;

    this.activeOptionIndex = -1;

    if (markAsTouched) {
      this.onTouched();
    }
  }

  /*
   * ==========================================================
   * SELECTION
   * ==========================================================
   */

  isSelected(option: any): boolean {

    const value = this.getOptionValue(option);

    return this.selectedValues.some(
      selected => this.valuesEqual(selected, value)
    );
  }

  toggleSelection(option: any): void {

    if (this.isDropdownDisabled) {
      return;
    }

    const value = this.getOptionValue(option);

    if (this.isSelected(option)) {

      this.selectedValues = this.selectedValues.filter(
        selected => !this.valuesEqual(selected, value)
      );

    } else {

      this.selectedValues = [
        ...this.selectedValues,
        value
      ];
    }

    this.emitChanges();
  }

  selectAll(): void {

    if (this.isDropdownDisabled) {
      return;
    }

    const values = this.options.map(
      option => this.getOptionValue(option)
    );

    this.selectedValues = values.filter(
      (value, index) =>
        values.findIndex(
          item => this.valuesEqual(item, value)
        ) === index
    );

    this.emitChanges();

    this.selectAllClicked.emit(this.selectedValues);
  }

  clearAll(): void {

    if (this.isDropdownDisabled) {
      return;
    }

    this.selectedValues = [];

    this.emitChanges();

    this.clearAllClicked.emit();
  }

  private emitChanges(): void {

    this.onChange(this.selectedValues);

    this.selectionChange.emit(this.selectedValues);
  }

  /*
   * ==========================================================
   * DISPLAY
   * ==========================================================
   */

  get hasSelection(): boolean {
    return this.selectedValues.length > 0;
  }

  get selectedCount(): number {
    return this.selectedValues.length;
  }

  getSelectedText(): string {

    if (!this.selectedValues.length) {
      return this.placeholder;
    }

    if (this.selectedValues.length > 1) {
      return `${this.selectedValues.length} selected`;
    }

    const selectedOption = this.options.find(
      option => this.isSelected(option)
    );

    return selectedOption
      ? this.getOptionText(selectedOption)
      : '1 selected';
  }

  getOptionText(option: any): string {

    if (option == null) {
      return '';
    }

    if (typeof this.textAccessor === 'function') {
      return String(this.textAccessor(option) ?? '');
    }

    if (typeof option !== 'object') {
      return String(option);
    }

    return String(option[this.textAccessor] ?? '');
  }

  getOptionValue(option: any): any {

    if (option == null) {
      return null;
    }

    if (this.bindValue == null) {
      return option;
    }

    return typeof this.bindValue === 'function'
      ? this.bindValue(option)
      : option[this.bindValue];
  }

  getOptionId(option: any): string {

    const index = this.options.indexOf(option);

    return `multi-select-${index}`;
  }

  /*
   * ==========================================================
   * SEARCH
   * ==========================================================
   */

  onSearchChange(): void {

    this.currentPage = 1;

    this.activeOptionIndex =
      this.filteredOptions.length > 0 ? 0 : -1;
  }

  get filteredOptions(): any[] {

    const search = this.searchText.trim().toLowerCase();

    if (!this.searchable || !search) {
      return this.options ?? [];
    }

    return (this.options ?? []).filter(
      option =>
        this.getOptionText(option)
          .toLowerCase()
          .includes(search)
    );
  }

  /*
   * ==========================================================
   * PAGINATION
   * ==========================================================
   */

  get paginationEnabled(): boolean {

    return (
      this.pageSize > 0 &&
      this.filteredOptions.length > this.pageSize
    );
  }

  get totalPages(): number {

    if (this.pageSize <= 0) {
      return 1;
    }

    return Math.max(
      1,
      Math.ceil(this.filteredOptions.length / this.pageSize)
    );
  }

  get pagedOptions(): any[] {

    const options = this.filteredOptions;

    if (this.pageSize <= 0) {
      return options;
    }

    const startIndex =
      (this.currentPage - 1) * this.pageSize;

    return options.slice(
      startIndex,
      startIndex + this.pageSize
    );
  }

  get firstVisibleResult(): number {

    if (!this.filteredOptions.length) {
      return 0;
    }

    if (this.pageSize <= 0) {
      return 1;
    }

    return (
      (this.currentPage - 1) * this.pageSize
    ) + 1;
  }

  get lastVisibleResult(): number {

    if (!this.filteredOptions.length) {
      return 0;
    }

    if (this.pageSize <= 0) {
      return this.filteredOptions.length;
    }

    return Math.min(
      this.currentPage * this.pageSize,
      this.filteredOptions.length
    );
  }

  goToPreviousPage(event?: Event): void {

    event?.preventDefault();
    event?.stopPropagation();

    if (this.currentPage <= 1) {
      return;
    }

    this.currentPage--;

    this.activeOptionIndex = 0;
  }

  goToNextPage(event?: Event): void {

    event?.preventDefault();
    event?.stopPropagation();

    if (this.currentPage >= this.totalPages) {
      return;
    }

    this.currentPage++;

    this.activeOptionIndex = 0;
  }

  /*
   * ==========================================================
   * KEYBOARD
   * ==========================================================
   */

  onTriggerKeydown(event: KeyboardEvent): void {

    if (this.isDropdownDisabled) {
      return;
    }

    switch (event.key) {

      case 'ArrowDown':
      case 'ArrowUp':

        event.preventDefault();

        if (!this.isOpen) {
          this.openDropdown();
        } else {
          this.moveActiveOption(
            event.key === 'ArrowDown' ? 1 : -1
          );
        }

        break;

      case 'Escape':

        if (this.isOpen) {
          event.preventDefault();
          this.closeDropdown();
        }

        break;

      case 'Tab':
        this.closeDropdown();
        break;
    }
  }

  onPanelKeydown(event: KeyboardEvent): void {

    if (!this.isOpen) {
      return;
    }

    if (
      event.target instanceof HTMLInputElement &&
      event.target.type === 'text' &&
      !['ArrowDown', 'ArrowUp', 'Escape'].includes(event.key)
    ) {
      return;
    }

    switch (event.key) {

      case 'ArrowDown':
        event.preventDefault();
        this.moveActiveOption(1);
        break;

      case 'ArrowUp':
        event.preventDefault();
        this.moveActiveOption(-1);
        break;

      case 'Home':
        event.preventDefault();
        this.activeOptionIndex = 0;
        break;

      case 'End':
        event.preventDefault();
        this.activeOptionIndex =
          this.pagedOptions.length - 1;
        break;

      case 'Enter':
      case ' ':

        if (
          event.target instanceof HTMLButtonElement &&
          event.target !== this.elementRef.nativeElement
        ) {
          return;
        }

        event.preventDefault();
        this.toggleActiveOption();
        break;

      case 'Escape':
        event.preventDefault();
        this.closeDropdown();
        break;

      case 'Tab':
        this.closeDropdown();
        break;
    }
  }

  private moveActiveOption(direction: number): void {

    const options = this.pagedOptions;

    if (!options.length) {
      this.activeOptionIndex = -1;
      return;
    }

    const nextIndex = this.activeOptionIndex + direction;

    if (nextIndex >= options.length) {

      if (this.currentPage < this.totalPages) {
        this.currentPage++;
        this.activeOptionIndex = 0;
      } else {
        this.activeOptionIndex = 0;
      }

      return;
    }

    if (nextIndex < 0) {

      if (this.currentPage > 1) {

        this.currentPage--;

        this.activeOptionIndex =
          this.pagedOptions.length - 1;

      } else {

        this.activeOptionIndex =
          options.length - 1;
      }

      return;
    }

    this.activeOptionIndex = nextIndex;
  }

  private toggleActiveOption(): void {

    if (
      this.activeOptionIndex < 0 ||
      this.activeOptionIndex >= this.pagedOptions.length
    ) {
      return;
    }

    this.toggleSelection(
      this.pagedOptions[this.activeOptionIndex]
    );
  }

  private getInitialActiveIndex(): number {

    const options = this.pagedOptions;

    if (!options.length) {
      return -1;
    }

    const selectedIndex = options.findIndex(
      option => this.isSelected(option)
    );

    return selectedIndex >= 0 ? selectedIndex : 0;
  }

  /*
   * ==========================================================
   * OUTSIDE CLICK
   * ==========================================================
   */

  @HostListener('document:mousedown', ['$event'])
  onDocumentMouseDown(event: MouseEvent): void {

    if (!this.isOpen) {
      return;
    }

    if (
      !this.elementRef.nativeElement.contains(
        event.target as Node
      )
    ) {
      this.closeDropdown();
    }
  }

  /*
   * ==========================================================
   * HELPERS
   * ==========================================================
   */

  private valuesEqual(first: any, second: any): boolean {

    if (first === second) {
      return true;
    }

    if (first == null || second == null) {
      return false;
    }

    if (
      typeof first === 'object' ||
      typeof second === 'object'
    ) {
      return false;
    }

    return String(first) === String(second);
  }

  private getSelectedOptionPage(): number {

    if (this.pageSize <= 0 || !this.selectedValues.length) {
      return 1;
    }

    const selectedIndex = this.filteredOptions.findIndex(
      option => this.isSelected(option)
    );

    if (selectedIndex < 0) {
      return 1;
    }

    return Math.floor(selectedIndex / this.pageSize) + 1;
  }

  private ensureCurrentPageIsValid(): void {

    if (this.currentPage > this.totalPages) {
      this.currentPage = this.totalPages;
    }

    if (this.currentPage < 1) {
      this.currentPage = 1;
    }
  }
}