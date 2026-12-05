import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';

export type InquiryStatus = 'New' | 'Contacted' | 'Qualified' | 'Closed' | 'Spam';
export type InquiryKind = 'Callback' | 'SiteVisit' | 'PriceDetails' | 'Message';

export interface PropertyInquiry {
    id: number;
    code: string;
    property_id: string;
    property_title: string | null;
    kind: InquiryKind;
    name: string;
    phone: string;
    message: string | null;
    preferred_time: string | null;
    status: InquiryStatus;
    note: string | null;
    contacted_at: number | null;
    created_at: number;
}

export interface InquiryListResult {
    items: PropertyInquiry[];
    total: number;
    page: number;
    page_size: number;
    status_counts: Partial<Record<InquiryStatus, number>>;
}

interface Envelope<T = unknown> {
    success: boolean;
    data?: T;
    message?: string;
}

export const INQUIRY_STATUSES: { label: string; value: InquiryStatus }[] = [
    { label: 'New', value: 'New' },
    { label: 'Contacted', value: 'Contacted' },
    { label: 'Qualified', value: 'Qualified' },
    { label: 'Closed', value: 'Closed' },
    { label: 'Spam', value: 'Spam' }
];

export const INQUIRY_KIND_LABEL: Record<InquiryKind, string> = {
    Callback: 'Call back',
    SiteVisit: 'Site visit',
    PriceDetails: 'Price details',
    Message: 'Message'
};

export function inquirySeverity(s: InquiryStatus): 'info' | 'warn' | 'success' | 'secondary' | 'danger' {
    return { New: 'info', Contacted: 'warn', Qualified: 'success', Closed: 'secondary', Spam: 'danger' }[s] as 'info' | 'warn' | 'success' | 'secondary' | 'danger';
}

/** Staff-side API for enquiries sent from public property pages. Permissions are enforced server-side (content key `property_inquiries`). */
@Injectable({ providedIn: 'root' })
export class InquiryService {
    private http = inject(HttpClient);
    private url = `${environment.apiBaseUrl}/property-inquiries`;

    list(q: { page: number; page_size: number; search?: string; status?: InquiryStatus | null }): Observable<Envelope<InquiryListResult>> {
        let params = new HttpParams().set('page', q.page).set('page_size', q.page_size);
        if (q.search?.trim()) params = params.set('search', q.search.trim());
        if (q.status) params = params.set('status', q.status);
        return this.http.get<Envelope<InquiryListResult>>(this.url, { params });
    }

    update(id: number, patch: { status?: InquiryStatus; note?: string }) {
        return this.http.patch<Envelope>(`${this.url}/${id}`, patch);
    }
}
