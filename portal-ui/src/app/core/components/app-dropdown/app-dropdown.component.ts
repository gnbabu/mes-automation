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
  selector: 'app-dropdown',
  standalone: true,
  imports: [
    FormsModule,
    CommonModule
  ],
  templateUrl: './app-dropdown.component.html',
  styleUrls: ['./app-dropdown.component.css'],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(
        () => AppDropdownComponent
      ),
      multi: true
    }
  ]
})
export class AppDropdownComponent
  implements ControlValueAccessor, OnChanges {

  /*
   * ==========================================================
   * INPUTS
   * ==========================================================
   */

  @Input()
  options: any[] = [];

  @Input()
  placeholder: string = 'Select...';

  @Input()
  showPlaceholder: boolean = true;

  @Input()
  textAccessor:
    string |
    ((option: any) => string) = 'name';

  @Input()
  bindValue:
    string |
    ((option: any) => any) |
    null = null;

  @Input()
  disabled: boolean = false;

  @Input()
  selected: any = null;

  @Input()
  isInvalid: boolean = false;

  /*
   * Search is opt-in. Existing dropdowns remain unchanged
   * unless [searchable]="true" is added.
   */
  @Input()
  searchable: boolean = false;

  @Input()
  searchPlaceholder: string =
    'Search...';

  /*
   * Pagination is also opt-in through pageSize.
   *
   * A value of 0 or less means that all filtered options
   * are displayed without pagination.
   */
  @Input()
  pageSize: number = 0;

  /*
   * Optional message shown when the search returns no options.
   */
  @Input()
  noResultsText: string =
    'No options found.';

  /*
   * ==========================================================
   * OUTPUTS
   * ==========================================================
   */

  @Output()
  selectedChange =
    new EventEmitter<any>();

  @Output()
  selectionChange =
    new EventEmitter<any>();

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

  selectedValue: any = null;

  isDisabled = false;

  isOpen = false;

  searchText = '';

  currentPage = 1;

  activeOptionIndex = -1;

  /*
   * ControlValueAccessor callbacks.
   */
  onChange: (value: any) => void =
    () => { };

  onTouched: () => void =
    () => { };

  constructor(
    private elementRef:
      ElementRef<HTMLElement>
  ) {
  }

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

  ngOnChanges(
    changes: SimpleChanges
  ): void {

    /*
     * Re-resolve the selected option when the externally
     * bound value changes.
     */
    if (changes['selected']) {
      this.selectedValue =
        this.resolveOptionForValue(
          this.selected
        );
    }

    /*
     * Re-resolve when async options arrive.
     */
    if (changes['options']) {
      const externalValue =
        this.selectedValue != null
          ? this.getBoundValue(
            this.selectedValue
          )
          : this.selected;

      this.selectedValue =
        this.resolveOptionForValue(
          externalValue
        );

      this.currentPage = 1;

      this.ensureCurrentPageIsValid();
    }

    /*
     * Enforce a valid page size.
     */
    if (changes['pageSize']) {
      this.currentPage = 1;
      this.ensureCurrentPageIsValid();
    }

    /*
     * Close immediately if the component becomes disabled.
     */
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

  writeValue(
    value: any
  ): void {

    this.selected = value;

    this.selectedValue =
      this.resolveOptionForValue(
        value
      );
  }

  registerOnChange(
    fn: (value: any) => void
  ): void {

    this.onChange = fn;
  }

  registerOnTouched(
    fn: () => void
  ): void {

    this.onTouched = fn;
  }

  setDisabledState(
    isDisabled: boolean
  ): void {

    this.isDisabled =
      isDisabled;

    if (isDisabled) {
      this.closeDropdown();
    }
  }

  /*
   * ==========================================================
   * OPEN / CLOSE
   * ==========================================================
   */

  toggleDropdown(): void {
    if (this.isDropdownDisabled) {
      return;
    }

    if (this.isOpen) {
      this.closeDropdown();
      return;
    }

    this.openDropdown();
  }

  openDropdown(): void {
    if (
      this.isDropdownDisabled ||
      this.isOpen
    ) {
      return;
    }

    this.isOpen = true;

    this.currentPage =
      this.getSelectedOptionPage();

    this.activeOptionIndex =
      this.getInitialActiveIndex();

    if (this.searchable) {
      setTimeout(
        () => {
          this.searchInput
            ?.nativeElement
            .focus();
        }
      );
    }
  }

  closeDropdown(
    markAsTouched: boolean = true
  ): void {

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

  selectOption(
    option: any
  ): void {

    if (
      option == null ||
      this.isDropdownDisabled
    ) {
      return;
    }

    this.selectedValue =
      option;

    const emittedValue =
      this.getBoundValue(
        option
      );

    this.selected =
      emittedValue;

    this.onChange(
      emittedValue
    );

    this.onTouched();

    this.selectedChange.emit(
      emittedValue
    );

    this.selectionChange.emit(
      emittedValue
    );

    /*
     * The touched callback already ran above.
     */
    this.closeDropdown(false);
  }

  clearSelection(
    event?: Event
  ): void {

    event?.preventDefault();
    event?.stopPropagation();

    if (
      !this.showPlaceholder ||
      this.isDropdownDisabled
    ) {
      return;
    }

    this.selectedValue = null;
    this.selected = null;

    this.onChange(null);
    this.onTouched();

    this.selectedChange.emit(null);
    this.selectionChange.emit(null);

    this.closeDropdown(false);
  }

  isOptionSelected(
    option: any
  ): boolean {

    if (
      option == null ||
      this.selectedValue == null
    ) {
      return false;
    }

    /*
     * Whole-object binding.
     *
     * The selectedValue was resolved from this.options,
     * so compare object references directly.
     *
     * DO NOT use String(object), because every normal
     * object becomes "[object Object]".
     */
    if (this.bindValue == null) {

      if (
        typeof option === 'object' &&
        typeof this.selectedValue === 'object'
      ) {
        return (
          option ===
          this.selectedValue
        );
      }

      /*
       * Primitive option support.
       */
      return this.valuesEqual(
        option,
        this.selectedValue
      );
    }

    /*
     * bindValue mode.
     *
     * Example:
     *
     * bindValue="roleName"
     * model.userRole="TechAdmin"
     *
     * Compare each option.roleName directly against
     * the externally bound value.
     */
    const optionValue =
      this.getBoundValue(
        option
      );

    return this.valuesEqual(
      optionValue,
      this.selected
    );
  }

  /*
   * ==========================================================
   * DISPLAY
   * ==========================================================
   */

  get selectedOptionText(): string {
    if (this.selectedValue == null) {
      return this.placeholder;
    }

    return this.getOptionText(
      this.selectedValue
    );
  }

  get hasSelection(): boolean {
    return this.selectedValue != null;
  }

  getOptionText(
    option: any
  ): string {

    if (option == null) {
      return '';
    }

    if (
      typeof this.textAccessor ===
      'function'
    ) {
      return (
        this.textAccessor(option) ??
        ''
      );
    }

    /*
     * Primitive options are supported even when the default
     * textAccessor remains "name".
     */
    if (
      typeof option !== 'object'
    ) {
      return String(option);
    }

    return String(
      option[this.textAccessor] ??
      ''
    );
  }

  get isDropdownDisabled(): boolean {
    return (
      this.isDisabled ||
      this.disabled
    );
  }

  /*
   * ==========================================================
   * SEARCH
   * ==========================================================
   */

  onSearchChange(): void {
    this.currentPage = 1;

    this.activeOptionIndex =
      this.filteredOptions.length > 0
        ? 0
        : -1;
  }

  get filteredOptions(): any[] {
    const normalizedSearch =
      this.searchText
        .trim()
        .toLowerCase();

    if (
      !this.searchable ||
      !normalizedSearch
    ) {
      return this.options ?? [];
    }

    return (
      this.options ?? []
    ).filter(
      option =>
        this.getOptionText(option)
          .toLowerCase()
          .includes(
            normalizedSearch
          )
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
      this.filteredOptions.length >
      this.pageSize
    );
  }

  get totalPages(): number {
    if (this.pageSize <= 0) {
      return 1;
    }

    return Math.max(
      1,
      Math.ceil(
        this.filteredOptions.length /
        this.pageSize
      )
    );
  }

  get pagedOptions(): any[] {
    const options =
      this.filteredOptions;

    if (this.pageSize <= 0) {
      return options;
    }

    const startIndex =
      (this.currentPage - 1) *
      this.pageSize;

    return options.slice(
      startIndex,
      startIndex + this.pageSize
    );
  }

  get firstVisibleResult(): number {
    if (
      this.filteredOptions.length === 0
    ) {
      return 0;
    }

    if (this.pageSize <= 0) {
      return 1;
    }

    return (
      (this.currentPage - 1) *
      this.pageSize
    ) + 1;
  }

  get lastVisibleResult(): number {
    if (
      this.filteredOptions.length === 0
    ) {
      return 0;
    }

    if (this.pageSize <= 0) {
      return this.filteredOptions.length;
    }

    return Math.min(
      this.currentPage *
      this.pageSize,
      this.filteredOptions.length
    );
  }

  goToPreviousPage(
    event?: Event
  ): void {

    event?.preventDefault();
    event?.stopPropagation();

    if (this.currentPage <= 1) {
      return;
    }

    this.currentPage--;
    this.activeOptionIndex = 0;
  }

  goToNextPage(
    event?: Event
  ): void {

    event?.preventDefault();
    event?.stopPropagation();

    if (
      this.currentPage >=
      this.totalPages
    ) {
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

  onTriggerKeydown(
    event: KeyboardEvent
  ): void {

    if (this.isDropdownDisabled) {
      return;
    }

    switch (event.key) {
      case 'Enter':
      case ' ':
      case 'ArrowDown':
      case 'ArrowUp':
        event.preventDefault();

        if (!this.isOpen) {
          this.openDropdown();
        } else {
          this.handleOpenDropdownKey(
            event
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

  onPanelKeydown(
    event: KeyboardEvent
  ): void {

    if (!this.isOpen) {
      return;
    }

    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp':
      case 'Enter':
      case 'Escape':
      case 'Home':
      case 'End':
        event.preventDefault();

        this.handleOpenDropdownKey(
          event
        );

        break;

      case 'Tab':
        this.closeDropdown();
        break;
    }
  }

  private handleOpenDropdownKey(
    event: KeyboardEvent
  ): void {

    switch (event.key) {
      case 'ArrowDown':
        this.moveActiveOption(1);
        break;

      case 'ArrowUp':
        this.moveActiveOption(-1);
        break;

      case 'Home':
        if (
          this.pagedOptions.length > 0
        ) {
          this.activeOptionIndex = 0;
        }

        break;

      case 'End':
        if (
          this.pagedOptions.length > 0
        ) {
          this.activeOptionIndex =
            this.pagedOptions.length - 1;
        }

        break;

      case 'Enter':
        this.selectActiveOption();
        break;

      case 'Escape':
        this.closeDropdown();
        break;
    }
  }

  private moveActiveOption(
    direction: number
  ): void {

    const options =
      this.pagedOptions;

    if (options.length === 0) {
      this.activeOptionIndex = -1;
      return;
    }

    let nextIndex =
      this.activeOptionIndex +
      direction;

    /*
     * Move to the next page when Arrow Down passes the
     * last visible option.
     */
    if (
      nextIndex >= options.length
    ) {
      if (
        this.paginationEnabled &&
        this.currentPage <
        this.totalPages
      ) {
        this.currentPage++;
        this.activeOptionIndex = 0;
      } else {
        this.activeOptionIndex = 0;
      }

      return;
    }

    /*
     * Move to the previous page when Arrow Up passes the
     * first visible option.
     */
    if (nextIndex < 0) {
      if (
        this.paginationEnabled &&
        this.currentPage > 1
      ) {
        this.currentPage--;

        this.activeOptionIndex =
          this.pagedOptions.length - 1;
      } else {
        this.activeOptionIndex =
          options.length - 1;
      }

      return;
    }

    this.activeOptionIndex =
      nextIndex;
  }

  private selectActiveOption(): void {
    if (
      this.activeOptionIndex < 0 ||
      this.activeOptionIndex >=
      this.pagedOptions.length
    ) {
      return;
    }

    this.selectOption(
      this.pagedOptions[
      this.activeOptionIndex
      ]
    );
  }

  private getInitialActiveIndex(): number {
    const options =
      this.pagedOptions;

    if (options.length === 0) {
      return -1;
    }

    const selectedIndex =
      options.findIndex(
        option =>
          this.isOptionSelected(
            option
          )
      );

    return selectedIndex >= 0
      ? selectedIndex
      : 0;
  }

  /*
   * ==========================================================
   * OUTSIDE CLICK
   * ==========================================================
   */

  @HostListener(
    'document:mousedown',
    ['$event']
  )
  onDocumentMouseDown(
    event: MouseEvent
  ): void {

    if (!this.isOpen) {
      return;
    }

    const target =
      event.target as Node;

    if (
      !this.elementRef
        .nativeElement
        .contains(target)
    ) {
      this.closeDropdown();
    }
  }

  /*
   * ==========================================================
   * VALUE HELPERS
   * ==========================================================
   */

  private getBoundValue(
    option: any
  ): any {

    if (option == null) {
      return null;
    }

    if (this.bindValue == null) {
      return option;
    }

    return (
      typeof this.bindValue ===
      'function'
    )
      ? this.bindValue(option)
      : option[this.bindValue];
  }

  private resolveOptionForValue(
    value: any
  ): any {

    if (value == null) {
      return null;
    }

    const availableOptions =
      this.options ?? [];

    /*
     * Default mode binds the entire option.
     */
    if (this.bindValue == null) {
      const strictMatch =
        availableOptions.find(
          option => option === value
        );

      if (strictMatch !== undefined) {
        return strictMatch;
      }

      const looseMatch =
        availableOptions.find(
          option =>
            String(option) ===
            String(value)
        );

      return looseMatch ?? value;
    }

    /*
     * bindValue mode receives a primitive bound value and
     * resolves it back to the full option used internally.
     */
    return (
      availableOptions.find(
        option =>
          this.getBoundValue(option) ===
          value
      ) ??
      availableOptions.find(
        option =>
          String(
            this.getBoundValue(option)
          ) === String(value)
      ) ??
      null
    );
  }

  private valuesEqual(
    first: any,
    second: any
  ): boolean {

    /*
     * Strict equality handles normal matching,
     * including matching object references.
     */
    if (first === second) {
      return true;
    }

    if (
      first == null ||
      second == null
    ) {
      return false;
    }

    /*
     * Never convert objects to strings.
     *
     * String({}) becomes "[object Object]",
     * which would incorrectly make unrelated
     * objects appear equal.
     */
    if (
      typeof first === 'object' ||
      typeof second === 'object'
    ) {
      return false;
    }

    /*
     * Preserve the original loose primitive support:
     *
     * 1     <-> "1"
     * true  <-> "true"
     */
    return (
      String(first) === String(second)
    );
  }

  private getSelectedOptionPage():
    number {

    if (
      this.pageSize <= 0 ||
      this.selectedValue == null
    ) {
      return 1;
    }

    const selectedIndex =
      this.filteredOptions.findIndex(
        option =>
          this.isOptionSelected(
            option
          )
      );

    if (selectedIndex < 0) {
      return 1;
    }

    return (
      Math.floor(
        selectedIndex /
        this.pageSize
      ) + 1
    );
  }

  private ensureCurrentPageIsValid():
    void {

    if (
      this.currentPage >
      this.totalPages
    ) {
      this.currentPage =
        this.totalPages;
    }

    if (this.currentPage < 1) {
      this.currentPage = 1;
    }
  }
}