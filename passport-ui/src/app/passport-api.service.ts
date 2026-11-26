import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { API_BASE_URL } from './api.config';
import {
  ApiError,
  ApiResponse,
  MrzFieldValue,
  PassportReadResponse,
  PhotoResult,
  ReaderSelection,
  ReaderSettings,
  ReaderStatus,
} from './api.models';

@Injectable({ providedIn: 'root' })
export class PassportApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api`;

  getStatus(): Observable<ReaderStatus> {
    return this.http
      .get<ApiResponse<ReaderStatus>>(`${this.base}/reader/status`)
      .pipe(map((r) => r.data!));
  }

  getDevices(): Observable<ReaderSettings> {
    return this.http
      .get<ApiResponse<ReaderSettings>>(`${this.base}/reader/devices`)
      .pipe(map((r) => r.data!));
  }

  saveSettings(selection: ReaderSelection): Observable<ReaderSettings> {
    return this.http
      .put<ApiResponse<ReaderSettings>>(`${this.base}/reader/settings`, selection)
      .pipe(map((r) => r.data!));
  }

  readPassport(): Observable<PassportReadResponse> {
    return this.http
      .post<ApiResponse<PassportReadResponse>>(`${this.base}/passport/read`, null)
      .pipe(map((r) => r.data!));
  }

  readManual(mrz1: string, mrz2: string): Observable<PassportReadResponse> {
    return this.http
      .post<ApiResponse<PassportReadResponse>>(`${this.base}/passport/read-manual`, null, {
        params: { MRZ1: mrz1, MRZ2: mrz2 },
      })
      .pipe(map((r) => r.data!));
  }

  getField(endpoint: string): Observable<string> {
    return this.http
      .get<ApiResponse<MrzFieldValue>>(`${this.base}/passport/${endpoint}`)
      .pipe(map((r) => r.data!.value));
  }

  getPhoto(): Observable<PhotoResult> {
    return this.http
      .get(`${this.base}/passport/photo`, { responseType: 'blob', observe: 'response' })
      .pipe(
        map((res) => ({
          blob: res.body!,
          contentType: res.headers.get('Content-Type') ?? res.body!.type,
        })),
      );
  }
}

export function toApiError(err: unknown): ApiError {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0) {
      return {
        code: 'API_UNREACHABLE',
        message: `Cannot reach the API at ${API_BASE_URL}. Check that it is running and that CORS allows this page.`,
      };
    }

    const body = err.error as Partial<ApiResponse<unknown>> | null;
    if (body?.error?.code) {
      return body.error;
    }
  }

  return { code: 'UNKNOWN_ERROR', message: 'An unexpected error occurred.' };
}
