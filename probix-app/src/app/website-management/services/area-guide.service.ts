import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { AreaGuideList, AreaGuideListRequest, AreaGuideOption, AreaGuideOptionRequest, AreaGuideDetail, AreaGuideDetailRequest } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class AreaGuideListService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/AreaGuideList/${path}` : `${API_BASE}/AreaGuideList`);

    constructor(private http: HttpClient) {}

    getAll(): Observable<ApiResponse<AreaGuideList[]>> {
        return this.http.get<ApiResponse<AreaGuideList[]>>(this.apiUrl());
    }

    add(dto: AreaGuideListRequest): Observable<ApiResponse<AreaGuideList>> {
        return this.http.put<ApiResponse<AreaGuideList>>(this.apiUrl(), dto);
    }

    update(dto: AreaGuideListRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class AreaGuideOptionService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/AreaGuideOption/${path}` : `${API_BASE}/AreaGuideOption`);

    constructor(private http: HttpClient) {}

    getAll(areaListId?: number): Observable<ApiResponse<AreaGuideOption[]>> {
        const url = areaListId ? `${this.apiUrl()}?areaListId=${areaListId}` : this.apiUrl();
        return this.http.get<ApiResponse<AreaGuideOption[]>>(url);
    }

    add(dto: AreaGuideOptionRequest): Observable<ApiResponse<AreaGuideOption>> {
        return this.http.put<ApiResponse<AreaGuideOption>>(this.apiUrl(), dto);
    }

    update(dto: AreaGuideOptionRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class AreaGuideDetailService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/AreaGuideDetail/${path}` : `${API_BASE}/AreaGuideDetail`);

    constructor(private http: HttpClient) {}

    getAll(areaId?: number): Observable<ApiResponse<AreaGuideDetail[]>> {
        const url = areaId ? `${this.apiUrl()}?areaId=${areaId}` : this.apiUrl();
        return this.http.get<ApiResponse<AreaGuideDetail[]>>(url);
    }

    add(dto: AreaGuideDetailRequest): Observable<ApiResponse<AreaGuideDetail>> {
        return this.http.put<ApiResponse<AreaGuideDetail>>(this.apiUrl(), dto);
    }

    update(dto: AreaGuideDetailRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
