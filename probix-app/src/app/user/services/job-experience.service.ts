import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import { JobExperience } from '../models/job-experience.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class JobExperienceService {
    apiUrl = (path: string = '') => (path ? `${API_BASE}/JobExperience/${path}` : `${API_BASE}/JobExperience`);

    constructor(private http: HttpClient) {}

    getByUser(userId: number): Observable<ApiResponse<JobExperience[]>> {
        return this.http.get<ApiResponse<JobExperience[]>>(this.apiUrl(), { params: { userId } });
    }

    add(dto: JobExperience): Observable<ApiResponse<JobExperience>> {
        return this.http.put<ApiResponse<JobExperience>>(this.apiUrl(), dto);
    }

    update(dto: Partial<JobExperience> & { id: number }): Observable<ApiResponse<null>> {
        return this.http.patch<ApiResponse<null>>(this.apiUrl(), dto);
    }

    delete(id: number): Observable<ApiResponse<null>> {
        return this.http.delete<ApiResponse<null>>(this.apiUrl(`${id}`));
    }

    verify(id: number): Observable<ApiResponse<JobExperience>> {
        return this.http.put<ApiResponse<JobExperience>>(this.apiUrl(`${id}/verify`), {});
    }
}
