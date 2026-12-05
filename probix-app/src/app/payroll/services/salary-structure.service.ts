import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { SalaryStructure, SalaryStructureItem } from '../models/payroll.model';

const API_BASE = environment.apiBaseUrl;

export interface SalaryStructureSaveRequest {
    id?: number;
    name: string;
    user_id?: number | null;
    items: SalaryStructureItem[];
}

@Injectable({ providedIn: 'root' })
export class SalaryStructureService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/SalaryStructure/${path}` : `${API_BASE}/SalaryStructure`);

    constructor(private http: HttpClient) {}

    getDefault(): Observable<{ success: boolean; data: SalaryStructure | null }> {
        return this.http.get<{ success: boolean; data: SalaryStructure | null }>(this.apiUrl('default'));
    }

    getForUser(userId: number): Observable<{ success: boolean; data: SalaryStructure | null }> {
        return this.http.get<{ success: boolean; data: SalaryStructure | null }>(this.apiUrl(`user/${userId}`));
    }

    add(dto: SalaryStructureSaveRequest): Observable<{ success: boolean; data?: SalaryStructure; message?: string }> {
        return this.http.put<{ success: boolean; data?: SalaryStructure; message?: string }>(this.apiUrl(), dto);
    }

    update(dto: SalaryStructureSaveRequest): Observable<{ success: boolean; data?: SalaryStructure; message?: string }> {
        return this.http.patch<{ success: boolean; data?: SalaryStructure; message?: string }>(this.apiUrl(), dto);
    }
}
