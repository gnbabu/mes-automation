import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

interface HelpItem {
  title: string;
  description: string;
  icon: string;
  route: string;
}

@Component({
  selector: 'app-help',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    BreadcrumbComponent
  ],
  templateUrl: './help.component.html',
  styleUrls: ['./help.component.css']
})
export class HelpComponent {

  searchText = '';

  version = '1.0.0';

  environment = 'Automation Portal';

  recentUpdates: string[] = [
    'Help Center introduced',
    'Notification enhancements added',
    'Session timeout improvements',
    'UI responsiveness improvements'
  ];

  helpItems: HelpItem[] = [
    {
      title: 'Release Notes',
      description: 'View new features, enhancements and bug fixes.',
      icon: 'fas fa-rocket',
      route: '/help/release-notes'
    },
    {
      title: 'User Guide',
      description: 'Learn how to use the Automation Portal.',
      icon: 'fas fa-book',
      route: '/help/user-guide'
    },
    {
      title: 'FAQs',
      description: 'Frequently asked questions and answers.',
      icon: 'fas fa-circle-question',
      route: '/help/faq'
    },
    {
      title: 'Support',
      description: 'Get help and contact the support team.',
      icon: 'fas fa-headset',
      route: '/help/support'
    },
    {
      title: 'Feedback',
      description: 'Submit enhancement requests and suggestions.',
      icon: 'fas fa-comment-dots',
      route: '/help/feedback'
    },
    {
      title: 'Contact Us',
      description: 'View support contacts and escalation paths.',
      icon: 'fas fa-envelope',
      route: '/help/contact'
    }
  ];

  get filteredHelpItems(): HelpItem[] {

    if (!this.searchText?.trim()) {
      return this.helpItems;
    }

    const search = this.searchText.toLowerCase();

    return this.helpItems.filter(item =>
      item.title.toLowerCase().includes(search) ||
      item.description.toLowerCase().includes(search)
    );
  }
}