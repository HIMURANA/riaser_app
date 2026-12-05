import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Partner, PartnerRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class PartnerService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/Partner/${path}` : `${API_BASE}/Partner`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<Partner[]>> {
        return this.http.get<ApiResponse<Partner[]>>(this.apiUrl());
    }

    add(dto: PartnerRequest): Observable<ApiResponse<Partner>> {
        return this.http.put<ApiResponse<Partner>>(this.apiUrl(), dto);
    }

    update(dto: PartnerRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
