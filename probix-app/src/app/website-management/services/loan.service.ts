import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { LoanBenefit, LoanBenefitRequest, LoanBank, LoanBankRequest, LoanApply } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class LoanBenefitService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/LoanBenefit/${path}` : `${API_BASE}/LoanBenefit`);
    constructor(private http: HttpClient) {}
    getAll(): Observable<ApiResponse<LoanBenefit[]>> {
        return this.http.get<ApiResponse<LoanBenefit[]>>(this.apiUrl());
    }
    add(dto: LoanBenefitRequest): Observable<ApiResponse<LoanBenefit>> {
        return this.http.put<ApiResponse<LoanBenefit>>(this.apiUrl(), dto);
    }
    update(dto: LoanBenefitRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class LoanBankService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/LoanBank/${path}` : `${API_BASE}/LoanBank`);
    constructor(private http: HttpClient) {}
    getAll(): Observable<ApiResponse<LoanBank[]>> {
        return this.http.get<ApiResponse<LoanBank[]>>(this.apiUrl());
    }
    add(dto: LoanBankRequest): Observable<ApiResponse<LoanBank>> {
        return this.http.put<ApiResponse<LoanBank>>(this.apiUrl(), dto);
    }
    update(dto: LoanBankRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class LoanApplyService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/LoanApply/${path}` : `${API_BASE}/LoanApply`);
    constructor(private http: HttpClient) {}
    getAll(): Observable<ApiResponse<LoanApply[]>> {
        return this.http.get<ApiResponse<LoanApply[]>>(this.apiUrl());
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
