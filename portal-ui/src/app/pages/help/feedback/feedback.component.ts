import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

@Component({
  selector: 'app-feedback',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    BreadcrumbComponent
  ],
  templateUrl: './feedback.component.html',
  styleUrls: ['./feedback.component.css']
})
export class FeedbackComponent {

  feedbackType = '';

  subject = '';

  description = '';

  submitted = false;

  submit(): void {

    console.log({
      feedbackType: this.feedbackType,
      subject: this.subject,
      description: this.description
    });

    this.submitted = true;
  }
}