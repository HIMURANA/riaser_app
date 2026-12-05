import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { EmployeeCreateRequest, EmployeeCreated, RoleOption } from '../models/employee-onboarding.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class EmployeeOnboardingService {
    private http = inject(HttpClient);

    getRoles(): Observable<{ success: boolean; data: RoleOption[] }> {
        return this.http.get<{ success: boolean; data: RoleOption[] }>(`${API_BASE}/Role`);
    }

    create(dto: EmployeeCreateRequest): Observable<{ success: boolean; data?: EmployeeCreated; message?: string }> {
        return this.http.post<{ success: boolean; data?: EmployeeCreated; message?: string }>(`${API_BASE}/EmployeeOnboarding/create`, dto);
    }
}
