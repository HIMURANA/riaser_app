import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { AdjustmentStatus, PayrollAdjustment } from '../models/payroll.model';

const API_BASE = environment.apiBaseUrl;

export interface PayrollAdjustmentSaveRequest {
    id?: number;
    user_id: number;
    pay_head_type_id: number;
    month: number;
    year: number;
    amount: number;
    reason: string;
}

@Injectable({ providedIn: 'root' })
export class PayrollAdjustmentService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/PayrollAdjustment/${path}` : `${API_BASE}/PayrollAdjustment`);

    constructor(private http: HttpClient) {}

    getAll(filters?: { userId?: number; month?: number; year?: number; status?: AdjustmentStatus }): Observable<{ success: boolean; data: PayrollAdjustment[] }> {
        const params = new URLSearchParams();
        if (filters?.userId) params.set('userId', String(filters.userId));
        if (filters?.month) params.set('month', String(filters.month));
        if (filters?.year) params.set('year', String(filters.year));
        if (filters?.status) params.set('status', filters.status);
        const query = params.toString();
        return this.http.get<{ success: boolean; data: PayrollAdjustment[] }>(`${this.apiUrl()}${query ? '?' + query : ''}`);
    }

    add(dto: PayrollAdjustmentSaveRequest): Observable<{ success: boolean; data?: PayrollAdjustment; message?: string }> {
        return this.http.put<{ success: boolean; data?: PayrollAdjustment; message?: string }>(this.apiUrl(), dto);
    }

    update(dto: PayrollAdjustmentSaveRequest): Observable<{ success: boolean; data?: PayrollAdjustment; message?: string }> {
        return this.http.patch<{ success: boolean; data?: PayrollAdjustment; message?: string }>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(this.apiUrl(`${id}`));
    }
}
