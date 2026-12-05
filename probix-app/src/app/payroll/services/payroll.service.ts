import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Payslip, PayrollRun } from '../models/payroll.model';

const API_BASE = environment.apiBaseUrl;

export interface GeneratePayrollRequest {
    month: number;
    year: number;
    branch_id?: number | null;
    department_id?: number | null;
}

export interface GeneratePayrollResult {
    run: PayrollRun;
    generated: { userId: number; payslipId: number; netPay: number }[];
    errors: { userId: number; message: string }[];
}

@Injectable({ providedIn: 'root' })
export class PayrollService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/Payroll/${path}` : `${API_BASE}/Payroll`);

    constructor(private http: HttpClient) {}

    generate(dto: GeneratePayrollRequest): Observable<{ success: boolean; data?: GeneratePayrollResult; message?: string }> {
        return this.http.post<{ success: boolean; data?: GeneratePayrollResult; message?: string }>(this.apiUrl('generate'), dto);
    }

    getRuns(year?: number, month?: number): Observable<{ success: boolean; data: PayrollRun[] }> {
        const params = new URLSearchParams();
        if (year) params.set('year', String(year));
        if (month) params.set('month', String(month));
        const query = params.toString();
        return this.http.get<{ success: boolean; data: PayrollRun[] }>(`${this.apiUrl('runs')}${query ? '?' + query : ''}`);
    }

    getRunPayslips(runId: number): Observable<{ success: boolean; data: Payslip[] }> {
        return this.http.get<{ success: boolean; data: Payslip[] }>(this.apiUrl(`runs/${runId}/payslips`));
    }

    getPayslips(year: number, month: number, branchId?: number | null, departmentId?: number | null): Observable<{ success: boolean; data: Payslip[] }> {
        const params = new URLSearchParams();
        params.set('year', String(year));
        params.set('month', String(month));
        if (branchId) params.set('branchId', String(branchId));
        if (departmentId) params.set('departmentId', String(departmentId));
        return this.http.get<{ success: boolean; data: Payslip[] }>(`${this.apiUrl('payslips')}?${params.toString()}`);
    }

    finalizeRun(runId: number): Observable<{ success: boolean; message?: string }> {
        return this.http.post<{ success: boolean; message?: string }>(this.apiUrl(`runs/${runId}/finalize`), {});
    }

    getPayslip(payslipId: number): Observable<{ success: boolean; data: Payslip; message?: string }> {
        return this.http.get<{ success: boolean; data: Payslip; message?: string }>(this.apiUrl(`payslip/${payslipId}`));
    }

    getMyPayslips(year?: number): Observable<{ success: boolean; data: Payslip[] }> {
        const query = year ? `?year=${year}` : '';
        return this.http.get<{ success: boolean; data: Payslip[] }>(`${this.apiUrl('my-payslips')}${query}`);
    }

    /** Payslip history for a specific employee — self or, for HR, any employee (used by the Profile page's Payslips tab). */
    getForUser(userId: number, year?: number): Observable<{ success: boolean; data: Payslip[] }> {
        const query = year ? `?year=${year}` : '';
        return this.http.get<{ success: boolean; data: Payslip[] }>(`${this.apiUrl(`user/${userId}`)}${query}`);
    }

    downloadPayslipPdf(payslipId: number): Observable<Blob> {
        return this.http.get(this.apiUrl(`payslip/${payslipId}/pdf`), { responseType: 'blob' });
    }
}
