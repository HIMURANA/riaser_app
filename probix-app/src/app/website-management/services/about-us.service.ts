import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { AboutUsData } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class AboutUsService {
    apiUrl = `${API_BASE}/AboutUs`;

    constructor(private http: HttpClient) {}

    get(): Observable<ApiResponse<AboutUsData | null>> {
        return this.http.get<ApiResponse<AboutUsData | null>>(this.apiUrl);
    }

    save(dto: AboutUsData): Observable<ApiResponse<AboutUsData>> {
        return this.http.put<ApiResponse<AboutUsData>>(this.apiUrl, dto);
    }
}
