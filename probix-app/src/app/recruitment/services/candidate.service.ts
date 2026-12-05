import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Candidate, CandidateRequest, CandidateStatus, CvExtractResult } from '../models/candidate.model';

const API_BASE = environment.apiBaseUrl;

interface Envelope<T = unknown> {
    success: boolean;
    data?: T;
    message?: string;
    duplicate_id?: number;
    ai_message?: string | null;
}

@Injectable({ providedIn: 'root' })
export class CandidateService {
    private http = inject(HttpClient);

    private url = (path: string = '') => (path ? `${API_BASE}/Candidate/${path}` : `${API_BASE}/Candidate`);

    getAll(jobCircularId?: number): Observable<Envelope<Candidate[]>> {
        let params = new HttpParams();
        if (jobCircularId) params = params.set('job_circular_id', jobCircularId);
        return this.http.get<Envelope<Candidate[]>>(this.url(), { params });
    }

    getById(id: number): Observable<Envelope<Candidate>> {
        return this.http.get<Envelope<Candidate>>(this.url(`${id}`));
    }

    add(dto: CandidateRequest): Observable<Envelope<{ id: number }>> {
        return this.http.put<Envelope<{ id: number }>>(this.url(), dto);
    }

    update(dto: CandidateRequest): Observable<Envelope> {
        return this.http.patch<Envelope>(this.url(), dto);
    }

    setStatus(id: number, status: CandidateStatus): Observable<Envelope> {
        return this.http.patch<Envelope>(this.url(`${id}/status`), { status });
    }

    delete(id: number): Observable<Envelope> {
        return this.http.delete<Envelope>(this.url(`${id}`));
    }

    /** Stores the CV and returns AI-extracted fields to pre-fill the add form (nothing is saved as a candidate yet). */
    extractCv(file: File): Observable<Envelope<CvExtractResult>> {
        const form = new FormData();
        form.append('file', file);
        return this.http.post<Envelope<CvExtractResult>>(this.url('cv/extract'), form);
    }

    uploadCv(id: number, file: File, parse: boolean): Observable<Envelope> {
        const form = new FormData();
        form.append('file', file);
        return this.http.post<Envelope>(this.url(`${id}/cv`), form, { params: { parse } });
    }

    reparse(id: number): Observable<Envelope> {
        return this.http.post<Envelope>(this.url(`${id}/reparse`), {});
    }

    /** The CV endpoint needs the bearer token, so fetch as a blob rather than linking to it directly. */
    downloadCv(id: number): Observable<HttpResponse<Blob>> {
        return this.http.get(this.url(`${id}/cv`), { observe: 'response', responseType: 'blob' });
    }
}
