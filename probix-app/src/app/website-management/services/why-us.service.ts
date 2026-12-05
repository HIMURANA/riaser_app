import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { WhyUs, WhyUsRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class WhyUsService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/WhyUs/${path}` : `${API_BASE}/WhyUs`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<WhyUs[]>> {
        return this.http.get<ApiResponse<WhyUs[]>>(this.apiUrl());
    }

    add(dto: WhyUsRequest): Observable<ApiResponse<WhyUs>> {
        return this.http.put<ApiResponse<WhyUs>>(this.apiUrl(), dto);
    }

    update(dto: WhyUsRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
