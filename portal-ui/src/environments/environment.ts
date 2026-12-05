export const environment = {
  production: false,
  environmentName: 'Development',
  apiUrl: 'https://localhost:7147/api',
  displayName: 'Development Environment',
  appTitle: 'LOCAL - MES Automation',
  sessionTimeoutMinutes: 30,
  sessionWarningMinutes: 5,
  tenantId: 'b699068d-c14b-454b-a0bc-10918cf075d3',
  clientId: '458d0329-79ee-4747-84c3-9ccacc8e439d',
  authority: 'https://login.microsoftonline.com/b699068d-c14b-454b-a0bc-10918cf075d3',
  redirectUri: 'http://localhost:4200',
  apiScope: 'api://458d0329-79ee-4747-84c3-9ccacc8e439d/Automation.Access',
  ssoCallbackUri: 'http://localhost:4200/auth/callback',
  postLogoutRedirectUri: 'http://localhost:4200/login'
};
