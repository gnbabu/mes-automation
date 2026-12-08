import { Routes } from '@angular/router';

import { authGuard } from './core/guards/auth.guard';
import { loginGuard } from './core/guards/login.guard';
import { navigationGuard } from './core/guards/navigation.guard';
import { unsavedChangesGuard } from './core/guards/unsaved-changes.guard';

export const routes: Routes = [
  {
    path: '',
    redirectTo: 'login',
    pathMatch: 'full',
  },
  {
    path: 'login',
    loadComponent: () =>
      import(
        './pages/auth/login/login.component'
      ).then(
        m => m.LoginComponent
      ),
    canActivate: [
      loginGuard
    ],
  },
  {
    path: 'auth/callback',
    loadComponent: () =>
      import(
        './pages/auth/sso-callback/sso-callback.component'
      ).then(
        m => m.SsoCallbackComponent
      ),
  },
  {
    path: 'register',
    loadComponent: () =>
      import(
        './pages/auth/register/register.component'
      ).then(
        m => m.RegisterComponent
      ),
  },
  {
    path: 'reset-password',
    loadComponent: () =>
      import(
        './pages/auth/reset-password/reset-password.component'
      ).then(
        m => m.ResetPasswordComponent
      ),
  },
  {
    path: '',
    loadComponent: () =>
      import(
        './pages/layout/layout.component'
      ).then(
        m => m.LayoutComponent
      ),
    children: [
      {
        path: 'dashboard',
        loadComponent: () =>
          import(
            './pages/dashboard/dashboard.component'
          ).then(
            m => m.DashboardComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode: 'DASHBOARD'
        },
      },

      // =====================================================
      // TEST CASE EXECUTION
      // =====================================================

      {
        path: 'test-case-execution-panel',
        loadComponent: () =>
          import(
            './pages/test-case-execution-panel/test-case-execution-panel.component'
          ).then(
            m => m.TestCaseExecutionPanelComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'TEST_CASE_EXECUTION_PANEL'
        },
      },
      {
        path:
          'test-case-execution-panel/history/:testCaseAssignmentId',
        loadComponent: () =>
          import(
            './pages/test-case-execution-panel/test-case-execution-history/test-case-execution-history.component'
          ).then(
            m =>
              m.TestCaseExecutionHistoryComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'TEST_CASE_EXECUTION_PANEL'
        },
      },

      // =====================================================
      // TEST DATA MANAGEMENT
      // =====================================================

      {
        path: 'test-data-management',
        loadComponent: () =>
          import(
            './pages/test-data-management-v2/test-data-management-v2.component'
          ).then(
            m =>
              m.TestDataManagementV2Component
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        canDeactivate: [
          unsavedChangesGuard
        ],
        data: {
          navigationCode:
            'TEST_DATA_MANAGEMENT'
        },
      },

      // =====================================================
      // USER MANAGEMENT
      // =====================================================

      {
        path: 'users',
        loadComponent: () =>
          import(
            './pages/users/users.component'
          ).then(
            m => m.UsersComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode: 'USER_MANAGEMENT'
        },
      },
      {
        path: 'users/new',
        loadComponent: () =>
          import(
            './pages/users/add-edit-user.component'
          ).then(
            m => m.AddEditUserComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode: 'USER_MANAGEMENT'
        },
      },
      {
        path: 'users/edit/:id',
        loadComponent: () =>
          import(
            './pages/users/add-edit-user.component'
          ).then(
            m => m.AddEditUserComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode: 'USER_MANAGEMENT'
        },
      },

      // =====================================================
      // TEST CASE ASSIGNMENT
      // =====================================================

      {
        path: 'test-case-assignment-user',
        loadComponent: () =>
          import(
            './pages/test-case-assignment-user/test-case-assignment-user.component'
          ).then(
            m =>
              m.TestCaseAssignmentUserComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'TEST_CASE_ASSIGNMENT'
        },
      },
      {
        path:
          'test-case-assignment-user-history',
        loadComponent: () =>
          import(
            './pages/test-case-assignment-user/test-case-assignment-user-history/test-case-assignment-user-history.component'
          ).then(
            m =>
              m.TestCaseAssignmentUserHistoryComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'TEST_CASE_ASSIGNMENT'
        },
      },

      // =====================================================
      // RELEASE MANAGEMENT
      // =====================================================

      {
        path: 'release-management',
        loadComponent: () =>
          import(
            './pages/release-management/release-management.component'
          ).then(
            m => m.ReleaseManagementComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'RELEASE_MANAGEMENT'
        },
      },
      {
        path: 'release-management/new',
        loadComponent: () =>
          import(
            './pages/release-management/release-form/release-form.component'
          ).then(
            m => m.ReleaseFormComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'RELEASE_MANAGEMENT'
        },
      },
      {
        path: 'release-management/edit/:id',
        loadComponent: () =>
          import(
            './pages/release-management/release-form/release-form.component'
          ).then(
            m => m.ReleaseFormComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'RELEASE_MANAGEMENT'
        },
      },
      {
        path: 'release-management/:id',
        loadComponent: () =>
          import(
            './pages/release-management/release-details/release-details.component'
          ).then(
            m => m.ReleaseDetailsComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'RELEASE_MANAGEMENT'
        },
      },

      // =====================================================
      // RECURRING SCHEDULES
      // =====================================================

      {
        path: 'recurring-schedules',
        loadComponent: () =>
          import(
            './pages/recurring-schedules/recurring-schedules.component'
          ).then(
            m => m.RecurringSchedulesComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'RECURRING_SCHEDULES'
        },
      },
      {
        path: 'recurring-schedules/new',
        loadComponent: () =>
          import(
            './pages/recurring-schedules/recurring-schedule-form/recurring-schedule-form.component'
          ).then(
            m =>
              m.RecurringScheduleFormComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'RECURRING_SCHEDULES'
        },
      },
      {
        path:
          'recurring-schedules/:id/edit',
        loadComponent: () =>
          import(
            './pages/recurring-schedules/recurring-schedule-form/recurring-schedule-form.component'
          ).then(
            m =>
              m.RecurringScheduleFormComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'RECURRING_SCHEDULES'
        },
      },
      {
        path:
          'recurring-schedules/:id/history',
        loadComponent: () =>
          import(
            './pages/recurring-schedules/recurring-schedule-history/recurring-schedule-history.component'
          ).then(
            m =>
              m.RecurringScheduleHistoryComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'RECURRING_SCHEDULES'
        },
      },

      // =====================================================
      // ENVIRONMENT MANAGEMENT
      // =====================================================

      {
        path: 'environment-management',
        loadComponent: () =>
          import(
            './pages/environment-management/environment-management.component'
          ).then(
            m =>
              m.EnvironmentManagementComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'ENVIRONMENT_MANAGEMENT'
        },
      },
      {
        path: 'environment-management/new',
        loadComponent: () =>
          import(
            './pages/environment-management/environment-form/environment-form.component'
          ).then(
            m =>
              m.EnvironmentFormComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'ENVIRONMENT_MANAGEMENT'
        },
      },
      {
        path:
          'environment-management/edit/:id',
        loadComponent: () =>
          import(
            './pages/environment-management/environment-form/environment-form.component'
          ).then(
            m =>
              m.EnvironmentFormComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'ENVIRONMENT_MANAGEMENT'
        },
      },

      // =====================================================
      // ACTIVITY LOG
      // =====================================================

      {
        path: 'activity-log',
        loadComponent: () =>
          import(
            './pages/activity-log/activity-log.component'
          ).then(
            m => m.ActivityLogComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode: 'ACTIVITY_LOG'
        },
      },

      // =====================================================
      // TEST SUITE REPOSITORY
      // =====================================================

      {
        path: 'test-suite-repository',
        loadComponent: () =>
          import(
            './pages/test-suite-repository/test-suite-repository.component'
          ).then(
            m =>
              m.TestSuiteRepositoryComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'TEST_SUITE_REPOSITORY'
        },
      },

      // =====================================================
      // CREDENTIAL CONFIGURATION
      // =====================================================

      {
        path: 'credential-configuration',
        loadComponent: () =>
          import(
            './pages/credential-configuration/credential-configuration.component'
          ).then(
            m =>
              m.CredentialConfigurationComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode:
            'CREDENTIAL_CONFIGURATION'
        },
      },

      // =====================================================
      // SETTINGS
      // =====================================================

      {
        path: 'settings',
        loadComponent: () =>
          import(
            './pages/settings/settings.component'
          ).then(
            m => m.SettingsComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode: 'SETTINGS'
        },
      },

      // =====================================================
      // NOTIFICATIONS
      // =====================================================

      {
        path: 'notifications',
        loadComponent: () =>
          import(
            './pages/notifications/notifications.component'
          ).then(
            m => m.NotificationsComponent
          ),
        canActivate: [
          authGuard,
          navigationGuard
        ],
        data: {
          navigationCode: 'NOTIFICATIONS'
        },
      },

      // =====================================================
      // HELP
      //
      // Help remains authenticated-only because these routes
      // are not currently governed by separate RoleNavigation
      // permission records.
      // =====================================================

      {
        path: 'help',
        loadComponent: () =>
          import(
            './pages/help/help.component'
          ).then(
            m => m.HelpComponent
          ),
        canActivate: [
          authGuard
        ],
      },
      {
        path: 'help/release-notes',
        loadComponent: () =>
          import(
            './pages/help/release-notes/release-notes.component'
          ).then(
            m => m.ReleaseNotesComponent
          ),
        canActivate: [
          authGuard
        ],
      },
      {
        path: 'help/faq',
        loadComponent: () =>
          import(
            './pages/help/faq/faq.component'
          ).then(
            m => m.FaqComponent
          ),
        canActivate: [
          authGuard
        ],
      },
      {
        path: 'help/user-guide',
        loadComponent: () =>
          import(
            './pages/help/user-guide/user-guide.component'
          ).then(
            m => m.UserGuideComponent
          ),
        canActivate: [
          authGuard
        ],
      },
      {
        path: 'help/support',
        loadComponent: () =>
          import(
            './pages/help/support/support.component'
          ).then(
            m => m.SupportComponent
          ),
        canActivate: [
          authGuard
        ],
      },
      {
        path: 'help/feedback',
        loadComponent: () =>
          import(
            './pages/help/feedback/feedback.component'
          ).then(
            m => m.FeedbackComponent
          ),
        canActivate: [
          authGuard
        ],
      },
      // =====================================================
      // RELEASE EXECUTION HISTORY
      // =====================================================

      {
        path: 'test-case-execution-panel/release-history/:releaseId',

        loadComponent: () =>
          import(
            './pages/test-case-execution-panel/test-case-execution-history/test-case-execution-history.component'
          ).then(
            m => m.TestCaseExecutionHistoryComponent
          ),

        canActivate: [
          authGuard,
          navigationGuard
        ],

        data: {
          navigationCode: 'TEST_CASE_EXECUTION_PANEL'
        },
      },

      // =====================================================
      // TEST SUITE EXECUTION HISTORY
      // =====================================================

      {
        path: 'test-case-execution-panel/test-suite-history/:testSuiteId',

        loadComponent: () =>
          import(
            './pages/test-case-execution-panel/test-case-execution-history/test-case-execution-history.component'
          ).then(
            m => m.TestCaseExecutionHistoryComponent
          ),

        canActivate: [
          authGuard,
          navigationGuard
        ],

        data: {
          navigationCode: 'TEST_CASE_EXECUTION_PANEL'
        },
      },
      {
        path: 'help/contact',
        loadComponent: () =>
          import(
            './pages/help/contact-us/contact-us.component'
          ).then(
            m => m.ContactUsComponent
          ),
        canActivate: [
          authGuard
        ],
      },
    ],
  },
];