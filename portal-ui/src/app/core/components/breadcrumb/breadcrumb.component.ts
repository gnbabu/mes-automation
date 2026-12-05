import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import {
  Component,
  EventEmitter,
  Input,
  Output
} from '@angular/core';

@Component({
  selector: 'app-breadcrumb',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule
  ],
  templateUrl: './breadcrumb.component.html',
  styleUrls: ['./breadcrumb.component.css'],
})
export class BreadcrumbComponent {

  /**
   * Examples:
   * ['Environment Management']
   *
   * ['Administration', 'Environment Management']
   *
   * ['Administration', 'Environment Management', 'Edit Environment']
   */
  @Input() items: string[] = [];

  @Output() helpClick = new EventEmitter<void>();

  showHelp(): void {
    this.helpClick.emit();
  }

  get currentPage(): string {
    return this.items.length
      ? this.items[this.items.length - 1]
      : '';
  }
}