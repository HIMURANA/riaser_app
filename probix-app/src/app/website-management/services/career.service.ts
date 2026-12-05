import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { CareerPageData, Job, JobRequest, CvBank } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class CareerPageService {
    apiUrl = `${API_BASE}/CareerPage`;
    constructor(private http: HttpClient) {}
    get(): Observable<ApiResponse<CareerPageData | null>> {
        return this.http.get<ApiResponse<CareerPageData | null>>(this.apiUrl);
    }
    save(dto: CareerPageData): Observable<ApiResponse<CareerPageData>> {
        return this.http.put<ApiResponse<CareerPageData>>(this.apiUrl, dto);
    }
}

@Injectable({ providedIn: 'root' })
export class JobService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/Job/${path}` : `${API_BASE}/Job`);
    constructor(private http: HttpClient) {}
    getAll(): Observable<ApiResponse<Job[]>> {
        return this.http.get<ApiResponse<Job[]>>(this.apiUrl());
    }
    add(dto: JobRequest): Observable<ApiResponse<Job>> {
        return this.http.put<ApiResponse<Job>>(this.apiUrl(), dto);
    }
    update(dto: JobRequest): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}

@Injectable({ providedIn: 'root' })
export class CvBankService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/CvBank/${path}` : `${API_BASE}/CvBank`);
    constructor(private http: HttpClient) {}
    getAll(): Observable<ApiResponse<CvBank[]>> {
        return this.http.get<ApiResponse<CvBank[]>>(this.apiUrl());
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
