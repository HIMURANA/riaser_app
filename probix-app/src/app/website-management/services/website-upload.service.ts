import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from './faq.service';

const API_BASE = environment.apiBaseUrl;

export interface UploadResult {
    url: string;
    name: string;
    type: 'image' | 'video';
}

@Injectable({ providedIn: 'root' })
export class WebsiteUploadService {
    constructor(private http: HttpClient) {}

    upload(file: File): Observable<ApiResponse<UploadResult>> {
        const formData = new FormData();
        formData.append('file', file);
        return this.http.post<ApiResponse<UploadResult>>(`${API_BASE}/website-upload`, formData);
    }
}
