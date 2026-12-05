import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { IntakeStatus } from '../models/email-intake.model';

const API_BASE = environment.apiBaseUrl;

interface Envelope<T = unknown> {
    success: boolean;
    data?: T;
    message?: string;
}

@Injectable({ providedIn: 'root' })
export class EmailIntakeService {
    private http = inject(HttpClient);

    getStatus(): Observable<Envelope<IntakeStatus>> {
        return this.http.get<Envelope<IntakeStatus>>(`${API_BASE}/EmailIntake/status`);
    }

    /** Clears the history list (candidates are not touched). */
    clearHistory(): Observable<Envelope<IntakeStatus>> {
        return this.http.delete<Envelope<IntakeStatus>>(`${API_BASE}/EmailIntake/history`);
    }

    /** Reads the mailbox right now. */
    run(): Observable<Envelope<IntakeStatus>> {
        return this.http.post<Envelope<IntakeStatus>>(`${API_BASE}/EmailIntake/run`, {});
    }
}
