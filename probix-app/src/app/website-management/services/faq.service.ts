import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Faq, FaqRequest } from '../models/website.model';

const API_BASE = environment.apiBaseUrl;

export interface ApiResponse<T> {
    success: boolean;
    data: T;
    message?: string;
}

@Injectable({ providedIn: 'root' })
export class FaqService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/Faq/${path}` : `${API_BASE}/Faq`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<Faq[]>> {
        return this.http.get<ApiResponse<Faq[]>>(this.apiUrl());
    }

    add(dto: FaqRequest): Observable<ApiResponse<Faq>> {
        return this.http.put<ApiResponse<Faq>>(this.apiUrl(), dto);
    }

    update(dto: FaqRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
