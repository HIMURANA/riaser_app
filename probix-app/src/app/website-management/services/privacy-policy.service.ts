import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { PrivacyPolicyData } from '../models/website.model';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class PrivacyPolicyService {
    apiUrl = `${API_BASE}/PrivacyPolicy`;

    constructor(private http: HttpClient) {}

    get(): Observable<ApiResponse<PrivacyPolicyData | null>> {
        return this.http.get<ApiResponse<PrivacyPolicyData | null>>(this.apiUrl);
    }

    save(dto: PrivacyPolicyData): Observable<ApiResponse<PrivacyPolicyData>> {
        return this.http.put<ApiResponse<PrivacyPolicyData>>(this.apiUrl, dto);
    }
}
