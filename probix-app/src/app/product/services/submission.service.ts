import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { FollowUpResult, FollowUpView, OnboardingResult, OnboardingView, PersonOption, SubmissionDetail, SubmissionListQuery, SubmissionListResult, SubmissionStatus } from '../models/submission.model';

interface Envelope<T = unknown> {
    success: boolean;
    data?: T;
    message?: string;
    converted_product_id?: number;
}

const API_BASE = environment.apiBaseUrl;

/** Staff-side API for submissions coming from the public website. All calls are authenticated server-side. */
@Injectable({ providedIn: 'root' })
export class SubmissionService {
    private http = inject(HttpClient);
    private url = (path = '') => `${API_BASE}/property-submissions${path ? '/' + path : ''}`;

    list(q: SubmissionListQuery): Observable<Envelope<SubmissionListResult>> {
        let params = new HttpParams().set('page', q.page).set('page_size', q.page_size);
        const set = (k: string, v: unknown) => {
            if (v !== undefined && v !== null && v !== '' && v !== false) params = params.set(k, String(v));
        };
        set('search', q.search?.trim());
        set('status', q.status);
        set('level', q.level);
        set('assigned_to', q.assigned_to);
        set('unassigned', q.unassigned);
        set('duplicates', q.duplicates);
        set('from', q.from);
        set('to', q.to);
        set('sort', q.sort);
        set('dir', q.dir);
        return this.http.get<Envelope<SubmissionListResult>>(this.url(), { params });
    }

    /** Call-center queue: what I must call (everybody's with the see-all key). */
    followUps(q: { view: FollowUpView; mine?: boolean; search?: string; assigned_to?: number | null; source?: string | null; page: number; page_size: number }) {
        let params = new HttpParams().set('view', q.view).set('page', q.page).set('page_size', q.page_size);
        if (q.mine) params = params.set('mine', 'true');
        if (q.search?.trim()) params = params.set('search', q.search.trim());
        if (q.assigned_to) params = params.set('assigned_to', q.assigned_to);
        if (q.source) params = params.set('source', q.source);
        return this.http.get<Envelope<FollowUpResult>>(this.url('follow-ups'), { params });
    }

    callCenterPeople() {
        return this.http.get<Envelope<PersonOption[]>>(this.url('call-center-people'));
    }

    /** People who can be chosen as the product person. */
    productPersons() {
        return this.http.get<Envelope<PersonOption[]>>(this.url('product-persons'));
    }

    sendToOnboarding(id: number, userId: number, note?: string) {
        return this.http.post<Envelope>(this.url(`${id}/send-to-onboarding`), { user_id: userId, note });
    }

    onboardingTasks(q: { view: OnboardingView; search?: string; page: number; page_size: number }) {
        let params = new HttpParams().set('view', q.view).set('page', q.page).set('page_size', q.page_size);
        if (q.search?.trim()) params = params.set('search', q.search.trim());
        return this.http.get<Envelope<OnboardingResult>>(this.url('onboarding-tasks'), { params });
    }

    get(id: number) {
        return this.http.get<Envelope<SubmissionDetail>>(this.url(`${id}`));
    }

    /** Photos are private: fetched as a blob through the authenticated endpoint (the auth interceptor adds the token). */
    image(id: number, imageId: number) {
        return this.http.get(this.url(`${id}/images/${imageId}`), { responseType: 'blob' });
    }

    update(id: number, patch: Record<string, unknown>) {
        return this.http.patch<Envelope<{ completion_score: number; level: string }>>(this.url(`${id}`), patch);
    }

    assign(id: number, userId: number | null, note?: string) {
        return this.http.post<Envelope>(this.url(`${id}/assign`), { user_id: userId, note });
    }

    setStatus(id: number, status: SubmissionStatus, note?: string, nextActionAt?: number | null) {
        return this.http.post<Envelope>(this.url(`${id}/status`), { status, note, next_action_at: nextActionAt ?? null });
    }

    addNote(id: number, note: string, contacted: boolean, nextActionAt?: number | null) {
        return this.http.post<Envelope>(this.url(`${id}/note`), { note, contacted, next_action_at: nextActionAt ?? null });
    }

    reject(id: number, reason: string) {
        return this.http.post<Envelope>(this.url(`${id}/reject`), { reason });
    }

    /** Field values for the DC form (snake_case, same keys as ProductBasicInfoRequest) so nothing is retyped. */
    prefill(id: number): Observable<Envelope<Record<string, any>>> {
        return this.http.get<Envelope<Record<string, any>>>(this.url(`${id}/prefill`));
    }

    /** What the owner originally ticked, for the amenities step of an already converted property. */
    byProduct(productId: number) {
        return this.http.get<Envelope<{ id: number; code: string; amenities: string[] } | null>>(this.url(`by-product/${productId}`));
    }
}
