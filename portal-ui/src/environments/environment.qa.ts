export const environment = {
  production: false,
  environmentName: 'QA',
  apiUrl: 'https://mesautoui.qa.omes.maximus.com/api',
  displayName: 'QA Environment',
  appTitle: 'QA - MES Automation',
  sessionTimeoutMinutes: 30,
  sessionWarningMinutes: 5,
  tenantId: 'b699068d-c14b-454b-a0bc-10918cf075d3',
  clientId: '458d0329-79ee-4747-84c3-9ccacc8e439d',
  authority: 'https://login.microsoftonline.com/b699068d-c14b-454b-a0bc-10918cf075d3',
  redirectUri: 'https://mesautoui.dev.omes.maximus.com',
  apiScope: 'api://458d0329-79ee-4747-84c3-9ccacc8e439d/Automation.Access',
  ssoCallbackUri: 'https://mesautoui.qa.omes.maximus.com/auth/callback',
  postLogoutRedirectUri: 'https://mesautoui.qa.omes.maximus.com/login'
};
