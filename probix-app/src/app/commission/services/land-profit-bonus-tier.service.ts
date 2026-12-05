import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { LandProfitBonusTier } from '../models/commission.model';

const API_BASE = environment.apiBaseUrl;

export interface LandProfitBonusTierSaveRequest {
    id?: number;
    min_profit: number;
    max_profit?: number | null;
    bonus_amount: number;
}

@Injectable({ providedIn: 'root' })
export class LandProfitBonusTierService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/LandProfitBonusTier/${path}` : `${API_BASE}/LandProfitBonusTier`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<{ success: boolean; data: LandProfitBonusTier[] }> {
        return this.http.get<{ success: boolean; data: LandProfitBonusTier[] }>(this.apiUrl());
    }

    add(dto: LandProfitBonusTierSaveRequest): Observable<{ success: boolean; data?: LandProfitBonusTier; message?: string }> {
        return this.http.put<{ success: boolean; data?: LandProfitBonusTier; message?: string }>(this.apiUrl(), dto);
    }

    update(dto: LandProfitBonusTierSaveRequest): Observable<{ success: boolean; data?: LandProfitBonusTier; message?: string }> {
        return this.http.patch<{ success: boolean; data?: LandProfitBonusTier; message?: string }>(this.apiUrl(), dto);
    }

    toggleActive(id: number): Observable<{ success: boolean; data?: LandProfitBonusTier; message?: string }> {
        return this.http.patch<{ success: boolean; data?: LandProfitBonusTier; message?: string }>(this.apiUrl(`${id}/toggle-active`), {});
    }

    delete(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(this.apiUrl(`${id}`));
    }
}
