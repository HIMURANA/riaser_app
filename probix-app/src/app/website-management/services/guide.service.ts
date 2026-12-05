import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { GuideList, GuideListRequest, GuideDetail, GuideDetailRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class GuideListService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/GuideList/${path}` : `${API_BASE}/GuideList`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<GuideList[]>> {
        return this.http.get<ApiResponse<GuideList[]>>(this.apiUrl());
    }

    add(dto: GuideListRequest): Observable<ApiResponse<GuideList>> {
        return this.http.put<ApiResponse<GuideList>>(this.apiUrl(), dto);
    }

    update(dto: GuideListRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class GuideDetailService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/GuideDetail/${path}` : `${API_BASE}/GuideDetail`);

    constructor(private http: HttpClient) {}

    getAll(guideId?: number): Observable<ApiResponse<GuideDetail[]>> {
        const url = guideId ? `${this.apiUrl()}?guideId=${guideId}` : this.apiUrl();
        return this.http.get<ApiResponse<GuideDetail[]>>(url);
    }

    add(dto: GuideDetailRequest): Observable<ApiResponse<GuideDetail>> {
        return this.http.put<ApiResponse<GuideDetail>>(this.apiUrl(), dto);
    }

    update(dto: GuideDetailRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
