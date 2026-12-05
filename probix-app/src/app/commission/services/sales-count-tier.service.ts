import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { CommissionParticipantType, SalesCountTier } from '../models/commission.model';

const API_BASE = environment.apiBaseUrl;

export interface SalesCountTierSaveRequest {
    id?: number;
    participant_type: CommissionParticipantType;
    purpose?: number | null;
    min_ordinal: number;
    max_ordinal?: number | null;
    percentage: number;
    flat_bonus_amount?: number | null;
}

@Injectable({ providedIn: 'root' })
export class SalesCountTierService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/SalesCountTier/${path}` : `${API_BASE}/SalesCountTier`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<{ success: boolean; data: SalesCountTier[] }> {
        return this.http.get<{ success: boolean; data: SalesCountTier[] }>(this.apiUrl());
    }

    add(dto: SalesCountTierSaveRequest): Observable<{ success: boolean; data?: SalesCountTier; message?: string }> {
        return this.http.put<{ success: boolean; data?: SalesCountTier; message?: string }>(this.apiUrl(), dto);
    }

    update(dto: SalesCountTierSaveRequest): Observable<{ success: boolean; data?: SalesCountTier; message?: string }> {
        return this.http.patch<{ success: boolean; data?: SalesCountTier; message?: string }>(this.apiUrl(), dto);
    }

    toggleActive(id: number): Observable<{ success: boolean; data?: SalesCountTier; message?: string }> {
        return this.http.patch<{ success: boolean; data?: SalesCountTier; message?: string }>(this.apiUrl(`${id}/toggle-active`), {});
    }

    delete(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(this.apiUrl(`${id}`));
    }
}
