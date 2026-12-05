import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { BreadcrumbComponent } from 'app/core/components/breadcrumb/breadcrumb.component';

@Component({
  selector: 'app-release-notes',
  standalone: true,
  imports: [
    CommonModule,
    BreadcrumbComponent
  ],
  templateUrl: './release-notes.component.html',
  styleUrls: ['./release-notes.component.css']
})
export class ReleaseNotesComponent {

  releases = [
    {
      version: '1.0.0',
      releaseDate: 'October 2026',
      features: [
        'Help Center introduced',
        'Notification enhancements',
        'Improved dashboard navigation'
      ],
      fixes: [
        'Session timeout improvements',
        'UI responsiveness updates'
      ]
    }
  ];
}