import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { EResignationStatus, Resignation, ResignationApplyRequest } from '../models/resignation.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class ResignationService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/Resignation/${path}` : `${API_BASE}/Resignation`);

    constructor(private http: HttpClient) {}

    getForUser(userId: number): Observable<{ success: boolean; data: Resignation[] }> {
        return this.http.get<{ success: boolean; data: Resignation[] }>(`${this.apiUrl()}?userId=${userId}`);
    }

    getAll(status?: EResignationStatus): Observable<{ success: boolean; data: Resignation[] }> {
        const query = status ? `?status=${status}` : '';
        return this.http.get<{ success: boolean; data: Resignation[] }>(`${this.apiUrl('All')}${query}`);
    }

    apply(dto: ResignationApplyRequest): Observable<{ success: boolean; data?: Resignation; message?: string }> {
        return this.http.put<{ success: boolean; data?: Resignation; message?: string }>(this.apiUrl(), dto);
    }

    cancel(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(this.apiUrl(`${id}`));
    }

    approve(id: number, note?: string): Observable<{ success: boolean; message?: string }> {
        return this.http.put<{ success: boolean; message?: string }>(this.apiUrl(`${id}/approve`), { note });
    }

    reject(id: number, note?: string): Observable<{ success: boolean; message?: string }> {
        return this.http.put<{ success: boolean; message?: string }>(this.apiUrl(`${id}/reject`), { note });
    }
}
