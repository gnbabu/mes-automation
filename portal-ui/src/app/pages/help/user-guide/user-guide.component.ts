import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';
import { ActivatedRoute } from '@angular/router';

interface UserGuideSection {
  title: string;
  content: string;
}

@Component({
  selector: 'app-user-guide',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    BreadcrumbComponent
  ],
  templateUrl: './user-guide.component.html',
  styleUrls: ['./user-guide.component.css']
})
export class UserGuideComponent implements OnInit {

  constructor(
    private route: ActivatedRoute
  ) {
  }

  searchText = '';

  expandedIndexes = new Set<number>([0]);

  private readonly sectionMap: Record<string, number> = {
    'getting-started': 0,
    'dashboard': 1,
    'test-case-execution': 2,
    'test-data-management': 3,
    'release-management': 4,
    'environment-management': 5,
    'notifications': 6,
    'settings': 7,
    'user-management': 8,
    'troubleshooting': 9
  };

  guideSections: UserGuideSection[] = [
    {
      title: 'Getting Started',
      content: 'The Automation Portal centralizes release management, test execution, environment management, test data administration, notifications and reporting into a single platform.'
    },
    {
      title: 'Dashboard',
      content: 'The Dashboard provides quick access to assigned work, recent activity and important portal metrics.'
    },
    {
      title: 'Test Case Execution Panel',
      content: 'Use the Test Case Execution Panel to execute, manage and track test case results.'
    },
    {
      title: 'Test Data Management',
      content: 'Maintain and organize reusable test data records and testing scenarios.'
    },
    {
      title: 'Release Management',
      content: 'Create, update and maintain releases throughout the testing lifecycle.'
    },
    {
      title: 'Environment Management',
      content: 'Create, modify, enable and disable environments available within the portal.'
    },
    {
      title: 'Notifications',
      content: 'Review unread notifications, activity updates and important portal messages.'
    },
    {
      title: 'Settings',
      content: 'Manage user preferences and application configuration settings.'
    },
    {
      title: 'User Management',
      content: 'Administrators can create users, assign roles and manage portal access.'
    },
    {
      title: 'Troubleshooting',
      content: 'Common issues and recommended resolutions for portal users.'
    }
  ];

  ngOnInit(): void {

    this.route.queryParams.subscribe(params => {

      const section = params['section'];

      if (section) {
        this.openSection(section);
      }

    });

  }

  get filteredSections(): UserGuideSection[] {

    if (!this.searchText?.trim()) {
      return this.guideSections;
    }

    const search = this.searchText.toLowerCase();

    return this.guideSections.filter(section =>
      section.title.toLowerCase().includes(search) ||
      section.content.toLowerCase().includes(search)
    );
  }

  toggleSection(index: number): void {

    if (this.expandedIndexes.has(index)) {
      this.expandedIndexes.delete(index);
    } else {
      this.expandedIndexes.add(index);
    }
  }

  private openSection(section: string): void {

    const index = this.sectionMap[section];

    if (index === undefined) {
      return;
    }

    this.expandedIndexes.clear();

    this.expandedIndexes.add(index);

    setTimeout(() => {

      const sections =
        document.querySelectorAll('.accordion-item');

      sections[index]?.scrollIntoView({
        behavior: 'smooth',
        block: 'start'
      });

    }, 100);
  }
}