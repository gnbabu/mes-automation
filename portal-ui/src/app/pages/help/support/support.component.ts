import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

@Component({
  selector: 'app-support',
  standalone: true,
  imports: [
    CommonModule,
    BreadcrumbComponent
  ],
  templateUrl: './support.component.html',
  styleUrls: ['./support.component.css']
})
export class SupportComponent {

  supportEmail = 'automation-support@company.com';

  supportHours = [
    'Monday - Friday',
    '8:00 AM - 5:00 PM'
  ];

  escalationSteps = [
    'Create a support request.',
    'Provide detailed issue information and screenshots when applicable.',
    'Contact the support team.',
    'Critical issues are prioritized for immediate review.',
    'Management escalation may be initiated when necessary.'
  ];

  severityLevels = [
    {
      name: 'Critical',
      cssClass: 'critical',
      description: 'System unavailable or business operations blocked.'
    },
    {
      name: 'High',
      cssClass: 'high',
      description: 'Major functionality impacted with no practical workaround.'
    },
    {
      name: 'Medium',
      cssClass: 'medium',
      description: 'Partial functionality impact with an available workaround.'
    },
    {
      name: 'Low',
      cssClass: 'low',
      description: 'Minor issue, cosmetic defect, or enhancement request.'
    }
  ];

}