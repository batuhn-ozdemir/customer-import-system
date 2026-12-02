import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';

export interface ImportJob {
  id: string;
  fileName: string;
  fileSize: number;
  uploadedAt: string;
  status: string;
  startedAt: string | null;
  completedAt: string | null;
  totalRecords: number;
  processedRecords: number;
  successCount: number;
  errorCount: number;
  duplicateCount: number;
  progressPercent: number;
  durationSeconds: number | null;
  failureReason: string | null;
}

export interface ImportError {
  id: number;
  rowNumber: number;
  errorType: string;
  errorMessage: string;
  rawData: string | null;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);

  list(page: number, pageSize: number) {
    return this.http.get<Paged<ImportJob>>('/api/imports', { params: { page, pageSize } });
  }

  get(id: string) {
    return this.http.get<ImportJob>(`/api/imports/${id}`);
  }

  errors(id: string, type: string, page: number, pageSize: number) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (type) params = params.set('type', type);
    return this.http.get<Paged<ImportError>>(`/api/imports/${id}/errors`, { params });
  }

  upload(file: File) {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<ImportJob>('/api/imports', form);
  }

  exportUrl(id: string) {
    return `/api/imports/${id}/errors/export`;
  }
}