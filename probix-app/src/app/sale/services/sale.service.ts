import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Sale, SaleCommissionEntry, SaleExpense, SaleIndividualCommission, SaleStatus } from '../models/sale.model';

const API_BASE = environment.apiBaseUrl;

export interface SaleSaveRequest {
    id?: number;
    product_id: number;
    month: number;
    year: number;
    sale_date: number;
    total_commission: number;
    branch_id: number;
    sale_person_id: number;
    product_person_id?: number | null;
    data_collector_id?: number | null;
    lead_source_person_id?: number | null;
    call_center_person_id?: number | null;
    marketing_person_id?: number | null;
    accounts_person_id?: number | null;
    hr_person_id?: number | null;
    legal_person_id?: number | null;
    support_staff_person_id?: number | null;
    manager_id?: number | null;
    note?: string | null;
    expenses: SaleExpense[];
    individual_commissions: SaleIndividualCommission[];
}

@Injectable({ providedIn: 'root' })
export class SaleService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/Sale/${path}` : `${API_BASE}/Sale`);

    constructor(private http: HttpClient) {}

    getAll(filters?: { month?: number; year?: number; status?: SaleStatus; branchId?: number }): Observable<{ success: boolean; data: Sale[] }> {
        const params = new URLSearchParams();
        if (filters?.month) params.set('month', String(filters.month));
        if (filters?.year) params.set('year', String(filters.year));
        if (filters?.status) params.set('status', filters.status);
        if (filters?.branchId) params.set('branchId', String(filters.branchId));
        const query = params.toString();
        return this.http.get<{ success: boolean; data: Sale[] }>(`${this.apiUrl()}${query ? '?' + query : ''}`);
    }

    getById(id: number): Observable<{ success: boolean; data?: { sale: Sale; commissionEntries: SaleCommissionEntry[] }; message?: string }> {
        return this.http.get<{ success: boolean; data?: { sale: Sale; commissionEntries: SaleCommissionEntry[] }; message?: string }>(this.apiUrl(`${id}`));
    }

    add(dto: SaleSaveRequest): Observable<{ success: boolean; data?: Sale; message?: string }> {
        return this.http.put<{ success: boolean; data?: Sale; message?: string }>(this.apiUrl(), dto);
    }

    update(dto: SaleSaveRequest): Observable<{ success: boolean; data?: Sale; message?: string }> {
        return this.http.patch<{ success: boolean; data?: Sale; message?: string }>(this.apiUrl(), dto);
    }

    confirm(id: number): Observable<{ success: boolean; data?: Sale; message?: string }> {
        return this.http.post<{ success: boolean; data?: Sale; message?: string }>(this.apiUrl(`${id}/confirm`), {});
    }

    delete(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(this.apiUrl(`${id}`));
    }

    /** Candidate properties to link a sale to — Sell, Rent, and Land listings, across all onboarding statuses. */
    searchProducts(): Observable<{ success: boolean; data: any[] }> {
        return this.http.get<{ success: boolean; data: any[] }>(`${API_BASE}/product/basic`);
    }

    getProductDetail(productId: number): Observable<{ success: boolean; data: any }> {
        return this.http.get<{ success: boolean; data: any }>(`${API_BASE}/product/basic-info?id=${productId}`);
    }
}
