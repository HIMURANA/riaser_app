import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { EmployeeSalary } from '../models/payroll.model';

const API_BASE = environment.apiBaseUrl;

export interface EmployeeSalaryAssignRequest {
    user_id: number;
    gross_salary: number;
    salary_structure_id?: number | null;
    effective_from?: number | null;
    note?: string | null;
}

@Injectable({ providedIn: 'root' })
export class EmployeeSalaryService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/EmployeeSalary/${path}` : `${API_BASE}/EmployeeSalary`);

    constructor(private http: HttpClient) {}

    getForUser(userId: number): Observable<{ success: boolean; data: EmployeeSalary[] }> {
        return this.http.get<{ success: boolean; data: EmployeeSalary[] }>(this.apiUrl(`${userId}`));
    }

    assign(dto: EmployeeSalaryAssignRequest): Observable<{ success: boolean; data?: EmployeeSalary; message?: string }> {
        return this.http.put<{ success: boolean; data?: EmployeeSalary; message?: string }>(this.apiUrl(), dto);
    }
}
