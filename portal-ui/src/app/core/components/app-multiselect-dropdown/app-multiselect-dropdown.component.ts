import { CommonModule } from '@angular/common';

import {
  Component,
  ElementRef,
  EventEmitter,
  forwardRef,
  HostListener,
  Input,
  Output,
} from '@angular/core';

import {
  ControlValueAccessor,
  FormsModule,
  NG_VALUE_ACCESSOR,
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
      multi: true,
    },
  ],
})
export class AppMultiselectDropdownComponent
  implements ControlValueAccessor {

  @Input()
  options: any[] = [];

  @Input()
  placeholder = 'Select...';

  @Input()
  textAccessor: string | ((option: any) => string) = 'name';

  @Input()
  bindValue?: string;

  @Input()
  disabled = false;

  @Output()
  selectionChange =
    new EventEmitter<any[]>();

  @Output()
  selectAllClicked =
    new EventEmitter<any[]>();

  @Output()
  clearAllClicked =
    new EventEmitter<void>();


  selectedValues: any[] = [];

  isOpen = false;


  onChange: (value: any[]) => void =
    () => { };

  onTouched: () => void =
    () => { };


  constructor(
    private elRef: ElementRef
  ) { }


  writeValue(value: any[] | null): void {

    this.selectedValues =
      Array.isArray(value)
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


  setDisabledState(
    isDisabled: boolean
  ): void {

    this.disabled = isDisabled;
  }


  toggleDropdown(): void {

    if (this.disabled) {
      return;
    }

    this.isOpen =
      !this.isOpen;

    this.onTouched();
  }


  isSelected(option: any): boolean {

    const value =
      this.getOptionValue(option);

    return this.selectedValues.includes(
      value
    );
  }


  toggleSelection(option: any): void {

    if (this.disabled) {
      return;
    }

    const value =
      this.getOptionValue(option);

    if (this.isSelected(option)) {

      this.selectedValues =
        this.selectedValues.filter(
          x => x !== value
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

    if (this.disabled) {
      return;
    }

    this.selectedValues =
      this.options.map(
        option =>
          this.getOptionValue(option)
      );

    this.emitChanges();

    this.selectAllClicked.emit(
      this.selectedValues
    );
  }


  clearAll(): void {

    if (this.disabled) {
      return;
    }

    this.selectedValues = [];

    this.emitChanges();

    this.clearAllClicked.emit();
  }


  private emitChanges(): void {

    this.onChange(
      this.selectedValues
    );

    this.selectionChange.emit(
      this.selectedValues
    );
  }


  getSelectedText(): string {

    if (!this.selectedValues.length) {
      return this.placeholder;
    }

    const selectedOptions =
      this.options.filter(
        option =>
          this.isSelected(option)
      );

    if (!selectedOptions.length) {
      return this.placeholder;
    }

    return selectedOptions
      .map(option =>
        this.getOptionText(option)
      )
      .join(', ');
  }


  getOptionText(option: any): string {

    if (
      typeof this.textAccessor ===
      'function'
    ) {
      return this.textAccessor(option);
    }

    return option[
      this.textAccessor
    ];
  }


  getOptionValue(option: any): any {

    if (!this.bindValue) {
      return option;
    }

    return option[
      this.bindValue
    ];
  }


  getOptionId(option: any): string {

    const value =
      this.getOptionValue(option);

    return `multi-select-${String(value)}`;
  }


  @HostListener(
    'document:click',
    ['$event.target']
  )
  onClickOutside(
    targetElement: HTMLElement
  ): void {

    const clickedInside =
      this.elRef.nativeElement.contains(
        targetElement
      );

    if (!clickedInside) {
      this.isOpen = false;
    }
  }
}