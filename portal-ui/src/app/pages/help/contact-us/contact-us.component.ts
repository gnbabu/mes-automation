import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

@Component({
  selector: 'app-contact-us',
  standalone: true,
  imports: [
    CommonModule,
    BreadcrumbComponent
  ],
  templateUrl: './contact-us.component.html',
  styleUrls: ['./contact-us.component.css']
})
export class ContactUsComponent {

  contacts = [
    {
      title: 'Application Support',
      email: 'automation-support@company.com',
      description: 'General application support and troubleshooting.'
    },
    {
      title: 'QA Team',
      email: 'qa-team@company.com',
      description: 'Testing related questions and execution support.'
    },
    {
      title: 'Release Management',
      email: 'release-management@company.com',
      description: 'Release planning and deployment coordination.'
    },
    {
      title: 'Portal Administration',
      email: 'portal-admin@company.com',
      description: 'User access, permissions and portal administration.'
    }
  ];

}