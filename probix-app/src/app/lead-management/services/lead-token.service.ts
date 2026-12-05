import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

const API_BASE = environment.apiBaseUrl;

/** What the lead's Token step recorded; fields are empty for tokens saved before product and amount were required. */
export interface LeadTokenDetails {
    leadId: number;
    productId: number | null;
    tokenAmount: number | null;
    activityAt: number;
    remarks: string | null;
}

/** Body of PATCH /lead-token/{leadId}. */
export interface LeadTokenUpdate {
    product_id: number;
    token_amount: number;
    activity_at: number | null;
    remarks: string | null;
}

@Injectable({ providedIn: 'root' })
export class LeadTokenService {
    private http = inject(HttpClient);
    private url = `${API_BASE}/lead-token`;

    /** data is null when the lead has no Token step. */
    get(leadId: number): Observable<ApiResponse<LeadTokenDetails | null>> {
        return this.http.get<ApiResponse<LeadTokenDetails | null>>(`${this.url}/${leadId}`);
    }

    update(leadId: number, body: LeadTokenUpdate): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(`${this.url}/${leadId}`, body);
    }
}
