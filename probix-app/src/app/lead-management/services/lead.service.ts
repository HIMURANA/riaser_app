import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { Observable } from 'rxjs';

import { environment } from '@/environments/environment';
import { LeadAssignRequest, LeadJunkRequestCreate, LeadJunkRequestDecision, LeadJunkRequestList, LeadProgressRequest, LeadRequest, LeadSchedule, LeadScheduleComplete, LeadUpdateRequest } from '../models/lead.model';
import { ApiResponse } from '@/store/master/master.interface';

const API_BASE = environment.apiBaseUrl;

@Injectable({
    providedIn: 'root'
})
export class LeadService {
    apiUrl = (path: string) => `${API_BASE}/lead/${path}`;

    constructor(private http: HttpClient) {}

    // ✅ Mapping function

    find(id: string): Observable<any> {
        return this.http.get(this.apiUrl(`${id}`));
    }

    add(dto: LeadRequest): Observable<any> {
        return this.http.put(this.apiUrl('add'), dto);
    }

    update(dto: LeadUpdateRequest): Observable<any> {
        return this.http.patch(this.apiUrl('edit'), dto);
    }

    KYC(dto: LeadUpdateRequest): Observable<any> {
        return this.http.patch(this.apiUrl('edit?isKyc=true'), dto);
    }

    onProgress(dto: LeadProgressRequest): Observable<any> {
        return this.http.put(this.apiUrl('progress'), dto);
    }

    assign(dto: LeadAssignRequest): Observable<any> {
        return this.http.put(this.apiUrl('assign'), dto);
    }

    transfer(dto: LeadAssignRequest): Observable<any> {
        return this.http.put(this.apiUrl('transfer'), dto);
    }

    addSchedule(payload: LeadSchedule): Observable<any> {
        return this.http.put(this.apiUrl('follow-up'), payload);
    }

    getDetails(leadId: string | number): Observable<any> {
        return this.http.get(this.apiUrl(`details?leadId=${leadId}`));
    }

    completeSchedule(payload: FormData): Observable<any> {
        return this.http.put(this.apiUrl('follow-up/complete'), payload);
    }

    // ── Junk requests (sellers ask; the person who assigned the lead approves or reassigns) ──

    requestJunk(dto: LeadJunkRequestCreate): Observable<ApiResponse<{ id: number; leadId: number; reviewerId: number; followUpDate: number }>> {
        return this.http.post<ApiResponse<{ id: number; leadId: number; reviewerId: number; followUpDate: number }>>(`${API_BASE}/lead-junk-requests`, dto);
    }

    junkRequests(status: 'pending' | 'decided', scope?: 'mine' | 'all' | 'requested', search?: string): Observable<LeadJunkRequestList> {
        const params: Record<string, string> = { status };
        if (scope) params['scope'] = scope;
        if (search?.trim()) params['search'] = search.trim();
        return this.http.get<LeadJunkRequestList>(`${API_BASE}/lead-junk-requests`, { params });
    }

    approveJunk(id: number, dto: LeadJunkRequestDecision): Observable<ApiResponse<{ id: number; status: number }>> {
        return this.http.post<ApiResponse<{ id: number; status: number }>>(`${API_BASE}/lead-junk-requests/${id}/approve`, dto);
    }

    reassignJunkRequest(id: number, dto: LeadJunkRequestDecision): Observable<ApiResponse<{ id: number; status: number }>> {
        return this.http.post<ApiResponse<{ id: number; status: number }>>(`${API_BASE}/lead-junk-requests/${id}/reassign`, dto);
    }

    /** URL for the lead list with optional search (used in httpResource). */
    listUrl(params: {
        purpose?: number | string;
        from?: number | null;
        to?: number | null;
        seller?: number | string | null;
        customerCareId?: number | string | null;
        state?: string;
        missed?: string;
        search?: string | null;
    }): string {
        const q = new URLSearchParams();
        if (params.purpose != null) q.set('purpose', String(params.purpose));
        if (params.from != null) q.set('from', String(params.from));
        if (params.to != null) q.set('to', String(params.to));
        if (params.seller != null) q.set('seller', String(params.seller));
        if (params.customerCareId != null) q.set('customerCareId', String(params.customerCareId));
        if (params.state) q.set('state', params.state);
        if (params.missed) q.set('missed', params.missed);
        if (params.search?.trim()) q.set('search', params.search.trim());
        return `${API_BASE}/lead?${q.toString()}`;
    }

    /** URL for the lead follow-up panel endpoint. */
    followUpsPanelUrl(params: {
        range?: 'today' | 'tomorrow' | 'all';
        queue?: 'new' | 'today' | 'overdue' | 'tomorrow' | 'all';
        overdue?: boolean;
        sellerId?: number | null;
        search?: string | null;
        branchId?: number | null;
    }): string {
        const q = new URLSearchParams();
        if (params.queue) q.set('queue', params.queue);
        else if (params.range) q.set('range', params.range);
        if (params.overdue) q.set('overdue', 'true');
        if (params.sellerId) q.set('sellerId', String(params.sellerId));
        if (params.search?.trim()) q.set('search', params.search.trim());
        if (params.branchId) q.set('branchId', String(params.branchId));
        return `${API_BASE}/lead/follow-ups/panel?${q.toString()}`;
    }

    /** GET follow-ups panel (Observable, for widget that can't use httpResource). */
    getFollowUpsPanel(params: {
        range?: 'today' | 'tomorrow' | 'all';
        queue?: 'new' | 'today' | 'overdue' | 'tomorrow' | 'all';
        overdue?: boolean;
        sellerId?: number | null;
        search?: string | null;
        branchId?: number | null;
    }): Observable<any> {
        return this.http.get(this.followUpsPanelUrl(params));
    }

    /** GET the number shown on every follow-up tab: { new, overdue, today, tomorrow, all }. */
    getFollowUpsPanelCounts(params: { sellerId?: number | null; search?: string | null; branchId?: number | null }): Observable<any> {
        const q = new URLSearchParams();
        if (params.sellerId) q.set('sellerId', String(params.sellerId));
        if (params.search?.trim()) q.set('search', params.search.trim());
        if (params.branchId) q.set('branchId', String(params.branchId));
        return this.http.get(`${API_BASE}/lead/follow-ups/panel/counts?${q.toString()}`);
    }
}

