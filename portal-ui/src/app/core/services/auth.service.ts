import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import { BehaviorSubject, Observable } from 'rxjs';
import { HttpService } from './http.service';
import { IUsers, LoginRequest, RegisterRequest } from '@interfaces';
import { jwtDecode } from 'jwt-decode';
import { MsalService } from '@azure/msal-angular';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private logoutTimer: any;

  private readonly loginMethodKey = 'automationPortal.loginMethod';

  private currentUserSubject = new BehaviorSubject<IUsers | null>(
    this.getLoggedInUser(),
  );

  private currentUserSubjectNew = new BehaviorSubject<IUsers | null>(
    this.getLoggedInUserNew(),
  );

  currentUser$ = this.currentUserSubject.asObservable();

  constructor(
    private httpService: HttpService,
    private http: HttpClient,
    private router: Router,
    private msalService: MsalService
  ) { }

  login(
    loginRequest: LoginRequest
  ): Observable<any> {

    return this.httpService
      .post<{
        token: string;
        user: IUsers;
      }>(
        'Authentication/login',
        loginRequest
      )
      .pipe(
        tap(response => {

          localStorage.setItem(
            'token',
            response.token
          );

          /*
           * The current portal session was created using
           * the Automation Portal username/password flow.
           */
          sessionStorage.setItem(
            this.loginMethodKey,
            'password'
          );

          this.setCurrentUser(
            response.user
          );

          this.startAutoLogout(
            response.token
          );
        })
      );
  }

  ssoLogin(
    entraAccessToken: string
  ): Observable<{
    token: string;
    user: IUsers;
  }> {

    return this.http
      .post<{
        token: string;
        user: IUsers;
      }>(
        `${environment.apiUrl}/Authentication/sso-login`,
        {},
        {
          headers: {
            Authorization:
              `Bearer ${entraAccessToken}`
          }
        }
      )
      .pipe(
        tap(response => {

          /*
           * This is the Automation Portal JWT,
           * not the Microsoft Entra token.
           */
          localStorage.setItem(
            'token',
            response.token
          );

          /*
           * The current portal session was created through
           * Microsoft Entra ID/MSAL.
           */
          sessionStorage.setItem(
            this.loginMethodKey,
            'entra'
          );

          this.setCurrentUser(
            response.user
          );

          this.startAutoLogout(
            response.token
          );
        })
      );
  }

  getLoggedInUserGuid(): string {
    return this.getLoggedInUserNew()?.userId ?? '';
  }

  getLoggedInUserGuidNew(): string {
    return this.getLoggedInUserNew()?.userId ?? '';
  }

  setCurrentUser(user: IUsers): void {
    localStorage.setItem('currentUser', JSON.stringify(user));
    this.currentUserSubject.next(user);
  }

  setCurrentUserNew(user: IUsers): void {
    localStorage.setItem('currentUser', JSON.stringify(user));
    this.currentUserSubjectNew.next(user);
  }

  forgotPassword(email: string): Observable<{ message: string }> {
    return this.httpService.post<{ message: string }>(
      'Authentication/forgot-password',
      { email },
    );
  }

  forgotUsername(email: string): Observable<{ message: string }> {
    return this.httpService.post<{ message: string }>(
      'Authentication/forgot-username',
      { email }, // ✅ request body
    );
  }

  resetPassword(
    data: {
      token: string;
      newPassword: string;
    }
  ): Observable<{ message: string }> {

    return this.httpService.post<{
      message: string;
    }>(
      'Authentication/reset-password',
      data
    );
  }

  register(registerRequest: RegisterRequest): Observable<any> {
    return this.httpService
      .post<{
        result: boolean;
        message: string;
      }>('Authentication/register', registerRequest)
      .pipe(
        tap((response) => {
          if (response.result == true)
            this.router.navigate(['/login'], { replaceUrl: true });
        }),
      );
  }

  logout(): void {

    clearTimeout(
      this.logoutTimer
    );

    /*
     * Determine how THIS portal session
     * was authenticated.
     */
    const loginMethod =
      sessionStorage.getItem(
        this.loginMethodKey
      );

    /*
     * Clear Automation Portal session.
     */
    localStorage.removeItem(
      'token'
    );

    localStorage.removeItem(
      'currentUser'
    );

    sessionStorage.removeItem(
      'automationPortal.navigation'
    );

    sessionStorage.removeItem(
      this.loginMethodKey
    );

    this.currentUserSubject.next(
      null
    );

    this.currentUserSubjectNew.next(
      null
    );

    /*
     * Regular username/password login.
     *
     * MSAL must NOT be touched.
     */
    if (loginMethod !== 'entra') {

      this.router.navigate(
        ['/login'],
        {
          replaceUrl: true
        }
      );

      return;
    }

    /*
     * Entra session only.
     *
     * It is safe to interact with MSAL here because
     * this portal session came through the Entra flow.
     */
    const activeAccount =
      this.msalService.instance
        .getActiveAccount();

    this.msalService.logoutRedirect({
      account: activeAccount ?? undefined,

      postLogoutRedirectUri:
        environment.ssoCallbackUri
    }).subscribe({
      error: error => {
        console.error(
          '[SSO] Microsoft logout failed:',
          error
        );
      }
    });
  }


  getToken(): string | null {
    return localStorage.getItem('token');
  }

  isAuthenticated(): boolean {
    return !!this.getToken();
  }

  isLoggedIn(): boolean {
    return !!localStorage.getItem('token');
  }

  getLoggedInUser(): IUsers | null {
    const loggedInUser = localStorage.getItem('currentUser');

    if (!loggedInUser) return null;

    try {
      const user: IUsers = JSON.parse(loggedInUser);
      return user;
    } catch (e) {
      console.error('Error parsing currentUser from localStorage', e);
      return null;
    }
  }

  getLoggedInUserNew(): IUsers | null {
    const loggedInUser = localStorage.getItem('currentUser');

    if (!loggedInUser) return null;

    try {
      const user: IUsers = JSON.parse(loggedInUser);
      return user;
    } catch (e) {
      console.error('Error parsing currentUser from localStorage', e);
      return null;
    }
  }

  getLoggedInUserId(): string {

    const loggedInUser =
      localStorage.getItem(
        'currentUser'
      );

    if (!loggedInUser) {
      return '';
    }

    try {

      const user =
        JSON.parse(
          loggedInUser
        );

      return user.userId ?? '';

    } catch (e) {

      console.error(
        'Error parsing currentUser from localStorage',
        e
      );

      return '';
    }
  }

  isAdmin(): boolean {
    const user = this.getLoggedInUserNew();

    return user?.roleName?.toLowerCase() === 'admin';
  }

  isManager(): boolean {
    const user = this.getLoggedInUserNew();

    return user?.roleName?.toLowerCase() === 'manager';
  }

  canAccessManagerFeatures(): boolean {
    return this.isAdmin() || this.isManager();
  }

  isViewer(): boolean {
    const user = this.getLoggedInUserNew();

    return user?.roleName?.toLowerCase() === 'viewer';
  }

  isTester(): boolean {
    const user = this.getLoggedInUserNew();

    return user?.roleName?.toLowerCase() === 'tester';
  }

  startAutoLogout(token?: string): void {
    const jwt = token ?? this.getToken();
    if (!jwt) return;

    try {
      const decoded: any = jwtDecode(jwt);
      const exp = decoded.exp * 1000; // Convert to milliseconds
      const timeout = exp - Date.now();

      if (timeout > 0) {
        this.logoutTimer = setTimeout(() => this.logout(), timeout);
      } else {
        this.logout(); // Token already expired
      }
    } catch (e) {
      this.logout(); // Malformed token
    }
  }
}
