import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import { Education } from '../models/education.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class EducationService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/Education/${path}` : `${API_BASE}/Education`);

    constructor(private http: HttpClient) {}

    getByUser(userId: number): Observable<ApiResponse<Education[]>> {
        return this.http.get<ApiResponse<Education[]>>(this.apiUrl(), { params: { userId } });
    }

    add(dto: Education): Observable<ApiResponse<Education>> {
        return this.http.put<ApiResponse<Education>>(this.apiUrl(), dto);
    }

    update(dto: Partial<Education> & { id: number }): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }

    uploadAttachment(file: File): Observable<ApiResponse<{ url: string; name: string }>> {
        const formData = new FormData();
        formData.append('file', file);
        return this.http.post<ApiResponse<{ url: string; name: string }>>(this.apiUrl('upload-attachment'), formData);
    }
}
