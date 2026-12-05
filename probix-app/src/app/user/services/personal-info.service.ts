import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import { PersonalInfo } from '../models/personal-info.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class PersonalInfoService {
    apiUrl = (path: string) => `${API_BASE}/PersonalInfo/${path}`;

    constructor(private http: HttpClient) {}

    get(userId: number): Observable<ApiResponse<PersonalInfo | null>> {
        return this.http.get<ApiResponse<PersonalInfo | null>>(this.apiUrl(`${userId}`));
    }

    save(userId: number, dto: Partial<PersonalInfo>): Observable<ApiResponse<PersonalInfo>> {
        return this.http.patch<ApiResponse<PersonalInfo>>(this.apiUrl(`${userId}`), dto);
    }

    uploadAttachment(file: File): Observable<ApiResponse<{ url: string; name: string }>> {
        const formData = new FormData();
        formData.append('file', file);
        return this.http.post<ApiResponse<{ url: string; name: string }>>(this.apiUrl('upload-attachment'), formData);
    }

    uploadCv(file: File): Observable<ApiResponse<{ url: string; name: string }>> {
        const formData = new FormData();
        formData.append('file', file);
        return this.http.post<ApiResponse<{ url: string; name: string }>>(this.apiUrl('upload-cv'), formData);
    }

    downloadCvPdf(userId: number): Observable<Blob> {
        return this.http.get(this.apiUrl(`${userId}/cv-pdf`), { responseType: 'blob' });
    }
}
