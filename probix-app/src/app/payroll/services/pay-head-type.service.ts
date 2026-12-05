import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { PayHeadCategory, PayHeadType } from '../models/payroll.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class PayHeadTypeService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/PayHeadType/${path}` : `${API_BASE}/PayHeadType`);

    constructor(private http: HttpClient) {}

    getAll(category?: PayHeadCategory): Observable<{ success: boolean; data: PayHeadType[] }> {
        const query = category ? `?category=${category}` : '';
        return this.http.get<{ success: boolean; data: PayHeadType[] }>(`${this.apiUrl()}${query}`);
    }

    add(dto: Partial<PayHeadType>): Observable<{ success: boolean; data?: PayHeadType; message?: string }> {
        return this.http.put<{ success: boolean; data?: PayHeadType; message?: string }>(this.apiUrl(), dto);
    }

    update(dto: Partial<PayHeadType> & { id: number }): Observable<{ success: boolean; data?: PayHeadType; message?: string }> {
        return this.http.patch<{ success: boolean; data?: PayHeadType; message?: string }>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(this.apiUrl(`${id}`));
    }
}
