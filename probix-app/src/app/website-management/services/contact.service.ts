import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ContactPageData, ContactForm } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class ContactPageService {
    apiUrl = `${API_BASE}/ContactPage`;
    constructor(private http: HttpClient) {}
    get(): Observable<ApiResponse<ContactPageData | null>> {
        return this.http.get<ApiResponse<ContactPageData | null>>(this.apiUrl);
    }
    save(dto: ContactPageData): Observable<ApiResponse<ContactPageData>> {
        return this.http.put<ApiResponse<ContactPageData>>(this.apiUrl, dto);
    }
}

@Injectable({ providedIn: 'root' })
export class ContactFormService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/ContactForm/${path}` : `${API_BASE}/ContactForm`);
    constructor(private http: HttpClient) {}
    getAll(): Observable<ApiResponse<ContactForm[]>> {
        return this.http.get<ApiResponse<ContactForm[]>>(this.apiUrl());
    }
    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }
}
