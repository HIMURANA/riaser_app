import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { CommissionMode, CommissionParticipantType, CommissionRule } from '../models/commission.model';

const API_BASE = environment.apiBaseUrl;

export interface CommissionRuleSaveRequest {
    id?: number;
    participant_type: CommissionParticipantType;
    role_id?: number | null;
    department_id?: number | null;
    user_id?: number | null;
    purpose?: number | null;
    mode: CommissionMode;
    percentage?: number | null;
    fixed_amount?: number | null;
    self_generated_bonus_percentage?: number | null;
    description?: string | null;
}

@Injectable({ providedIn: 'root' })
export class CommissionRuleService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/CommissionRule/${path}` : `${API_BASE}/CommissionRule`);

    constructor(private http: HttpClient) {}

    getAll(filters?: { participantType?: CommissionParticipantType; purpose?: number | null }): Observable<{ success: boolean; data: CommissionRule[] }> {
        const params = new URLSearchParams();
        if (filters?.participantType) params.set('participantType', filters.participantType);
        if (filters?.purpose != null) params.set('purpose', String(filters.purpose));
        const query = params.toString();
        return this.http.get<{ success: boolean; data: CommissionRule[] }>(`${this.apiUrl()}${query ? '?' + query : ''}`);
    }

    add(dto: CommissionRuleSaveRequest): Observable<{ success: boolean; data?: CommissionRule; message?: string }> {
        return this.http.put<{ success: boolean; data?: CommissionRule; message?: string }>(this.apiUrl(), dto);
    }

    update(dto: CommissionRuleSaveRequest): Observable<{ success: boolean; data?: CommissionRule; message?: string }> {
        return this.http.patch<{ success: boolean; data?: CommissionRule; message?: string }>(this.apiUrl(), dto);
    }

    toggleActive(id: number): Observable<{ success: boolean; data?: CommissionRule; message?: string }> {
        return this.http.patch<{ success: boolean; data?: CommissionRule; message?: string }>(this.apiUrl(`${id}/toggle-active`), {});
    }

    delete(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(this.apiUrl(`${id}`));
    }
}
