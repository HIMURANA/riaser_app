import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { JobCircular, JobCircularRequest, JobCircularStatus } from '../models/job-circular.model';

const API_BASE = environment.apiBaseUrl;

interface Envelope<T = unknown> {
    success: boolean;
    data?: T;
    message?: string;
}

@Injectable({ providedIn: 'root' })
export class JobCircularService {
    private http = inject(HttpClient);

    private url = (path: string = '') => (path ? `${API_BASE}/JobCircular/${path}` : `${API_BASE}/JobCircular`);

    getAll(): Observable<Envelope<JobCircular[]>> {
        return this.http.get<Envelope<JobCircular[]>>(this.url());
    }

    getById(id: number): Observable<Envelope<JobCircular>> {
        return this.http.get<Envelope<JobCircular>>(this.url(`${id}`));
    }

    add(dto: JobCircularRequest): Observable<Envelope<{ id: number; code: string }>> {
        return this.http.put<Envelope<{ id: number; code: string }>>(this.url(), dto);
    }

    update(dto: JobCircularRequest): Observable<Envelope> {
        return this.http.patch<Envelope>(this.url(), dto);
    }

    setStatus(id: number, status: JobCircularStatus): Observable<Envelope> {
        return this.http.patch<Envelope>(this.url(`${id}/status`), { status });
    }

    delete(id: number): Observable<Envelope> {
        return this.http.delete<Envelope>(this.url(`${id}`));
    }
}
