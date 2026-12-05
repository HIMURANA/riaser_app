import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Letter, LetterRequest, ReadyCandidate, SendResult } from '../models/letter.model';

const API_BASE = environment.apiBaseUrl;

interface Envelope<T = unknown> {
    success: boolean;
    data?: T;
    message?: string;
    results?: SendResult[];
}

@Injectable({ providedIn: 'root' })
export class LetterService {
    private http = inject(HttpClient);

    private url = (path = '') => (path ? `${API_BASE}/Letter/${path}` : `${API_BASE}/Letter`);

    getReady(): Observable<Envelope<ReadyCandidate[]>> {
        return this.http.get<Envelope<ReadyCandidate[]>>(this.url('ready'));
    }

    getAll(candidateId?: number): Observable<Envelope<Letter[]>> {
        let params = new HttpParams();
        if (candidateId) params = params.set('candidate_id', candidateId);
        return this.http.get<Envelope<Letter[]>>(this.url(), { params });
    }

    getById(id: number): Observable<Envelope<Letter>> {
        return this.http.get<Envelope<Letter>>(this.url(`${id}`));
    }

    /** Default wording for the given details. */
    render(dto: LetterRequest): Observable<Envelope<{ body: string }>> {
        return this.http.post<Envelope<{ body: string }>>(this.url('render'), dto);
    }

    add(dto: LetterRequest): Observable<Envelope<{ id: number; reference_no: string }>> {
        return this.http.put<Envelope<{ id: number; reference_no: string }>>(this.url(), dto);
    }

    update(dto: LetterRequest): Observable<Envelope> {
        return this.http.patch<Envelope>(this.url(), dto);
    }

    delete(id: number): Observable<Envelope> {
        return this.http.delete<Envelope>(this.url(`${id}`));
    }

    send(id: number, email: boolean, whatsapp: boolean): Observable<Envelope> {
        return this.http.post<Envelope>(this.url(`${id}/send`), { email, whatsapp });
    }

    respond(id: number, status: 'Accepted' | 'Declined', note: string | null): Observable<Envelope> {
        return this.http.post<Envelope>(this.url(`${id}/respond`), { status, note });
    }

    withdraw(id: number): Observable<Envelope> {
        return this.http.post<Envelope>(this.url(`${id}/withdraw`), {});
    }

    /** Authenticated PDF (needs the bearer token, so fetched as a blob). */
    pdf(id: number): Observable<Blob> {
        return this.http.get(this.url(`${id}/pdf`), { responseType: 'blob' });
    }
}
