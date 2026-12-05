import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { MonthlyTarget } from '../models/commission.model';

const API_BASE = environment.apiBaseUrl;

export interface MonthlyTargetSaveRequest {
    id?: number;
    purpose: number;
    branch_id?: number | null;
    target_amount: number;
    effective_from: number;
}

@Injectable({ providedIn: 'root' })
export class MonthlyTargetService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/MonthlyTarget/${path}` : `${API_BASE}/MonthlyTarget`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<{ success: boolean; data: MonthlyTarget[] }> {
        return this.http.get<{ success: boolean; data: MonthlyTarget[] }>(this.apiUrl());
    }

    add(dto: MonthlyTargetSaveRequest): Observable<{ success: boolean; data?: MonthlyTarget; message?: string }> {
        return this.http.put<{ success: boolean; data?: MonthlyTarget; message?: string }>(this.apiUrl(), dto);
    }

    update(dto: MonthlyTargetSaveRequest): Observable<{ success: boolean; data?: MonthlyTarget; message?: string }> {
        return this.http.patch<{ success: boolean; data?: MonthlyTarget; message?: string }>(this.apiUrl(), dto);
    }

    toggleActive(id: number): Observable<{ success: boolean; data?: MonthlyTarget; message?: string }> {
        return this.http.patch<{ success: boolean; data?: MonthlyTarget; message?: string }>(this.apiUrl(`${id}/toggle-active`), {});
    }

    delete(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(this.apiUrl(`${id}`));
    }
}
