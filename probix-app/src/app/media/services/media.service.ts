import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import {
  MediaListQuery,
  MediaRequestCreate,
  MediaRequestDetail,
  MediaPriority,
  MediaShootType,
  PiCodeCheck
} from '@/media/models/media.model';

const API_BASE = environment.apiBaseUrl;

/** Writes for the media workflow. Every write returns the refreshed request detail. Reads use httpResource + these URL builders. */
@Injectable({ providedIn: 'root' })
export class MediaService {
  private http = inject(HttpClient);

  url = (path = '') => `${API_BASE}/media-request${path ? `/${path}` : ''}`;

  listUrl(q: MediaListQuery): string {
    const params = new URLSearchParams();
    if (q.statuses?.length) params.set('statuses', q.statuses.join(','));
    if (q.priority) params.set('priority', String(q.priority));
    if (q.mine) params.set('mine', 'true');
    if (q.includeClosed) params.set('includeClosed', 'true');
    if (q.search?.trim()) params.set('search', q.search.trim());
    const qs = params.toString();
    return this.url() + (qs ? `?${qs}` : '');
  }

  calendarUrl = (from: number, to: number) => this.url(`calendar?from=${from}&to=${to}`);
  workUrl = (path = '') => `${API_BASE}/media-work${path ? `/${path}` : ''}`;
  workKindsUrl = () => this.workUrl('kinds');
  workAssigneesUrl = (kind: number) => this.workUrl(`assignees?kind=${kind}`);
  detailUrl = (id: number) => this.url(String(id));
  propertiesUrl = (search?: string) => this.url(`properties${search ? `?search=${encodeURIComponent(search)}` : ''}`);
  assigneesUrl = (key: string) => this.url(`assignees?key=${encodeURIComponent(key)}`);
  piCheckUrl = (code: string, productId?: number) =>
    `${API_BASE}/product/pi-code/check?code=${encodeURIComponent(code)}${productId ? `&productId=${productId}` : ''}`;

  // ── Work planned on the calendar (no property request)
  createWork(body: { title: string; description?: string | null; kind: number; startAt: number; endAt?: number | null; quantity?: number | null; assigneeId?: number | null }) {
    return this.http.put<ApiResponse<{ id: number }>>(this.workUrl(), body);
  }

  updateWork(id: number, body: { title: string; description?: string | null; kind: number; startAt: number; endAt?: number | null; quantity?: number | null; assigneeId?: number | null }) {
    return this.http.patch<ApiResponse<{ id: number }>>(this.workUrl(String(id)), body);
  }

  /** 1 Planned, 2 In progress, 3 Done, 4 Cancelled */
  setWorkStatus(id: number, status: number, done?: { productId?: number | null; outputLink?: string | null; note?: string | null }) {
    return this.http.post<ApiResponse<{ id: number }>>(this.workUrl(`${id}/status`), { status, ...done });
  }

  // ── Step 1: product person
  create(body: MediaRequestCreate): Observable<ApiResponse<MediaRequestDetail>> {
    return this.http.put<ApiResponse<MediaRequestDetail>>(this.url(), body);
  }

  update(id: number, body: Partial<{ priority: MediaPriority; shootType: MediaShootType; planNote: string; preferredDate: number; remarks: string }>) {
    return this.http.patch<ApiResponse<MediaRequestDetail>>(this.url(String(id)), body);
  }

  cancel(id: number, reason?: string) {
    return this.http.post<ApiResponse<MediaRequestDetail>>(this.url(`${id}/cancel`), { reason });
  }

  // ── Step 2: shooter
  approve(id: number, scheduledDate: number, assigneeId?: number | null, note?: string | null) {
    return this.http.post<ApiResponse<MediaRequestDetail>>(this.url(`${id}/approve`), { scheduledDate, assigneeId, note });
  }

  reschedule(id: number, scheduledDate: number, reason: string) {
    return this.http.post<ApiResponse<MediaRequestDetail>>(this.url(`${id}/reschedule`), { scheduledDate, reason });
  }

  reject(id: number, reason: string) {
    return this.http.post<ApiResponse<MediaRequestDetail>>(this.url(`${id}/reject`), { reason });
  }

  shootDone(id: number, doneDate: number, rawMediaLink?: string | null, note?: string | null) {
    return this.http.post<ApiResponse<MediaRequestDetail>>(this.url(`${id}/shoot-done`), { doneDate, rawMediaLink, note });
  }

  sendBack(id: number, reason: string) {
    return this.http.post<ApiResponse<MediaRequestDetail>>(this.url(`${id}/send-back`), { reason });
  }

  // ── Step 3: QC
  assignPiCode(id: number, piCode: string) {
    return this.http.patch<ApiResponse<MediaRequestDetail>>(this.url(`${id}/pi-code`), { piCode });
  }

  checkPiCode(code: string, productId?: number) {
    return this.http.get<ApiResponse<PiCodeCheck>>(this.piCheckUrl(code, productId));
  }

  // ── Step 4: editors
  estimate(taskId: number, estStartAt: number, estCompleteAt: number) {
    return this.http.patch<ApiResponse<MediaRequestDetail>>(this.url(`edit-task/${taskId}/estimate`), { estStartAt, estCompleteAt });
  }

  editDone(taskId: number, outputLink?: string | null, note?: string | null) {
    return this.http.post<ApiResponse<MediaRequestDetail>>(this.url(`edit-task/${taskId}/done`), { outputLink, note });
  }
}

/** Server error text for a failed call: workflow errors come back as { success: false, message } with a 4xx status. */
export function apiErrorMessage(err: any): string {
  return err?.error?.message || err?.error?.error || err?.message || 'Something went wrong.';
}
