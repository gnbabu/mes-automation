import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

interface FaqItem {
  question: string;
  answer: string;
}

@Component({
  selector: 'app-faq',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    BreadcrumbComponent
  ],
  templateUrl: './faq.component.html',
  styleUrls: ['./faq.component.css']
})
export class FaqComponent {

  searchText = '';

  faqs: FaqItem[] = [
    {
      question: 'How do I create a new release?',
      answer: 'Navigate to Release Management and select Create Release. Complete the required fields and save the release.'
    },
    {
      question: 'How do I assign test cases to users?',
      answer: 'Managers can use the Test Case Assignment page to assign one or more test cases to testers.'
    },
    {
      question: 'Who can access Release Management?',
      answer: 'Release Management is restricted to Manager and Administrator roles.'
    },
    {
      question: 'How do I execute a test case?',
      answer: 'Open the Test Case Execution Panel, select a release and execute the desired test case.'
    },
    {
      question: 'Who can create environments?',
      answer: 'Only users with Administrator permissions can create or modify environments.'
    },
    {
      question: 'Why can I not delete an environment?',
      answer: 'An environment cannot be deleted if it is associated with one or more releases. Disable it instead.'
    },
    {
      question: 'How do notifications work?',
      answer: 'Notifications appear in the bell icon located at the bottom of the sidebar. Unread notifications display a badge count.'
    },
    {
      question: 'How do I update my application settings?',
      answer: 'Navigate to Settings and update the available options based on your permissions.'
    },
    {
      question: 'What should I do if I find a defect?',
      answer: 'Use the Feedback page or follow your team process for reporting defects and enhancement requests.'
    },
    {
      question: 'How do I contact support?',
      answer: 'Open the Support section within the Help Center to view support contacts and escalation information.'
    }
  ];

  get filteredFaqs(): FaqItem[] {

    if (!this.searchText?.trim()) {
      return this.faqs;
    }

    const search = this.searchText.toLowerCase();

    return this.faqs.filter(faq =>
      faq.question.toLowerCase().includes(search) ||
      faq.answer.toLowerCase().includes(search)
    );
  }

  expandedIndexes = new Set<number>([0]); // First FAQ open by default

    toggleFaq(index: number): void {

      if (this.expandedIndexes.has(index)) {
        this.expandedIndexes.delete(index);
      } else {
        this.expandedIndexes.add(index);
      }
    }
}