import { Injectable } from '@angular/core';
import {
  HttpClient,
  HttpParams,
  HttpHeaders,
  HttpContext
} from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { CommonToasterService } from '@services';
import {
  SKIP_GLOBAL_LOADING
} from '../interceptors/loading.interceptor';

@Injectable({ providedIn: 'root' })
export class HttpService {
  constructor(
    private http: HttpClient,
    private toaster: CommonToasterService,
  ) { }

  private getHeaders(): HttpHeaders {
    return new HttpHeaders({
      'Content-Type': 'application/json',
    });
  }

  private fullUrl(url: string): string {
    // Automatically appends the base URL if not already absolute
    return url.startsWith('http') ? url : `${environment.apiUrl}/${url}`;
  }

  get<T>(
    url: string,
    params: any = {},
    fromApi?: (json: any) => T,
    skipLoading: boolean = false
  ): Observable<T> {

    const context =
      skipLoading
        ? new HttpContext().set(
          SKIP_GLOBAL_LOADING,
          true
        )
        : new HttpContext();

    return this.http
      .get<any>(
        this.fullUrl(url),
        {
          headers:
            this.getHeaders(),

          params:
            new HttpParams({
              fromObject: params
            }),

          context
        }
      )
      .pipe(
        map(
          res =>
            fromApi
              ? fromApi(res)
              : res
        ),

        catchError(
          this.handleError.bind(this)
        )
      );
  }

  post<T>(
    url: string,
    model: any,
    toApi?: (model: any) => any,
    fromApi?: (json: any) => T,
  ): Observable<T> {
    const payload = toApi ? toApi(model) : model;
    return this.http
      .post<any>(this.fullUrl(url), payload, {
        headers: this.getHeaders(),
      })
      .pipe(
        map((res) => (fromApi ? fromApi(res) : res)),
        catchError(this.handleError.bind(this)),
      );
  }

  upload<T>(
    url: string,
    formData: FormData
  ): Observable<T> {

    return this.http.post<T>(
      this.fullUrl(url),
      formData
    );
  }

  put<T>(
    url: string,
    model: any,
    toApi?: (model: any) => any,
    fromApi?: (json: any) => T,
  ): Observable<T> {
    const payload = toApi ? toApi(model) : model;
    return this.http
      .post<any>(this.fullUrl(url), payload, {
        headers: this.getHeaders().set('X-HTTP-Method-Override', 'PUT'),
      })
      .pipe(
        map((res) => (fromApi ? fromApi(res) : res)),
        catchError(this.handleError.bind(this)),
      );
  }
  delete<T>(url: string): Observable<T> {
    return this.http
      .post<any>(this.fullUrl(url), null, {
        headers: this.getHeaders().set('X-HTTP-Method-Override', 'DELETE'),
      })
      .pipe(catchError(this.handleError.bind(this)));
  }

  getBlob(
    url: string
  ): Observable<Blob> {
    return this.http
      .get(
        this.fullUrl(url),
        {
          responseType: 'blob'
        }
      )
      .pipe(
        catchError(this.handleError.bind(this))
      );
  }

  private handleError(error: any) {
    if (error.status === 0) {
      // Network error or CORS or server down
      this.toaster.error(
        'Server is unreachable. Please try again later.',
        'Network Error',
      );
    } else if (error.status >= 500) {
      // Internal Server Error
      this.toaster.error(
        'Server error occurred. Please try again.',
        `Error ${error.status}`,
      );
    } else {
      // Other errors (like 400, 404, 409) - prefer the backend's own response body
      // (error.error) over the generic HttpErrorResponse.message ("Http failure
      // response for ...: 409 Conflict") - confirmed by direct testing that a
      // Conflict(ex.Message)-style ASP.NET response was previously always shown as
      // that generic text instead of the actual, specific reason returned.
      const backendMessage =
        typeof error.error === 'string' && error.error.trim()
          ? error.error
          : error.error?.message;

      this.toaster.warning(
        backendMessage || error.message || 'Unexpected error occurred.',
        `Error ${error.status}`,
      );
    }

    // You can log or format the error here as needed
    return throwError(() => error);
  }
  
}
