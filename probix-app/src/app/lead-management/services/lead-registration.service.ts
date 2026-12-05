import { environment } from '@/environments/environment';
import { LeadRegistrationCreate, LeadRegistrationFilter, LeadRegistrationList, LeadRegistrationUpdate } from '@/lead-management/models/lead-registration.model';
import { ApiResponse } from '@/store/master/master.interface';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class LeadRegistrationService {
    private http = inject(HttpClient);
    private url = `${API_BASE}/lead-registration`;

    list(filter: LeadRegistrationFilter): Observable<LeadRegistrationList> {
        let params = new HttpParams();
        if (filter.from != null) params = params.set('from', filter.from);
        if (filter.to != null) params = params.set('to', filter.to);
        if (filter.seller != null) params = params.set('seller', filter.seller);
        if (filter.leadId != null) params = params.set('leadId', filter.leadId);
        if (filter.search.trim()) params = params.set('search', filter.search.trim());
        return this.http.get<LeadRegistrationList>(this.url, { params });
    }

    create(body: LeadRegistrationCreate): Observable<ApiResponse<null>> {
        return this.http.put<ApiResponse<null>>(this.url, body);
    }

    update(id: number, body: LeadRegistrationUpdate): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(`${this.url}/${id}`, body);
    }
}
