import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { Board, CandidateMessage, CandidateStep, HiringStep, HiringStepRequest, ScheduleItem, SendMessageRequest, TemplateSubmitResult, WhatsAppTemplateInfo } from '../models/hiring.model';

const API_BASE = environment.apiBaseUrl;

interface Envelope<T = unknown> {
    success: boolean;
    data?: T;
    message?: string;
    not_configured?: boolean;
    results?: TemplateSubmitResult[];
    added?: number;
    all_steps_passed?: boolean;
    candidate_rejected?: boolean;
}

@Injectable({ providedIn: 'root' })
export class HiringService {
    private http = inject(HttpClient);

    private steps = (path = '') => `${API_BASE}/HiringStep${path}`;
    private pipeline = (path = '') => `${API_BASE}/Pipeline${path}`;

    // ── Steps of a circular ──
    getSteps(jobCircularId: number): Observable<Envelope<HiringStep[]>> {
        return this.http.get<Envelope<HiringStep[]>>(this.steps(), { params: { job_circular_id: jobCircularId } });
    }
    addStep(dto: HiringStepRequest): Observable<Envelope<{ id: number }>> {
        return this.http.put<Envelope<{ id: number }>>(this.steps(), dto);
    }
    updateStep(dto: HiringStepRequest): Observable<Envelope> {
        return this.http.patch<Envelope>(this.steps(), dto);
    }
    deleteStep(id: number): Observable<Envelope> {
        return this.http.delete<Envelope>(this.steps(`/${id}`));
    }
    reorderSteps(jobCircularId: number, orderedIds: number[]): Observable<Envelope> {
        return this.http.post<Envelope>(this.steps('/reorder'), { job_circular_id: jobCircularId, ordered_ids: orderedIds });
    }

    // ── Pipeline ──
    getBoard(jobCircularId: number): Observable<Envelope<Board>> {
        return this.http.get<Envelope<Board>>(this.pipeline('/board'), { params: { job_circular_id: jobCircularId } });
    }
    getCandidateSteps(candidateId: number): Observable<Envelope<CandidateStep[]>> {
        return this.http.get<Envelope<CandidateStep[]>>(this.pipeline(`/candidate/${candidateId}/steps`));
    }
    start(candidateId: number): Observable<Envelope> {
        return this.http.post<Envelope>(this.pipeline(`/candidate/${candidateId}/start`), {});
    }
    schedule(stepId: number, scheduledAt: number, venue: string | null, interviewer: string | null): Observable<Envelope> {
        return this.http.patch<Envelope>(this.pipeline(`/step/${stepId}/schedule`), { scheduled_at: scheduledAt, venue, interviewer });
    }
    recordResult(stepId: number, outcome: 'Passed' | 'Failed' | null, score: number | null, remark: string | null): Observable<Envelope> {
        return this.http.patch<Envelope>(this.pipeline(`/step/${stepId}/result`), { outcome, score, remark });
    }
    skip(stepId: number): Observable<Envelope> {
        return this.http.patch<Envelope>(this.pipeline(`/step/${stepId}/skip`), {});
    }
    reset(stepId: number): Observable<Envelope> {
        return this.http.patch<Envelope>(this.pipeline(`/step/${stepId}/reset`), {});
    }
    getSchedule(): Observable<Envelope<ScheduleItem[]>> {
        return this.http.get<Envelope<ScheduleItem[]>>(this.pipeline('/schedule'));
    }

    // ── Contact log ──
    getMessages(candidateId: number): Observable<Envelope<CandidateMessage[]>> {
        return this.http.get<Envelope<CandidateMessage[]>>(this.pipeline(`/candidate/${candidateId}/messages`));
    }
    sendMessage(candidateId: number, dto: SendMessageRequest): Observable<Envelope<{ status: string }>> {
        return this.http.post<Envelope<{ status: string }>>(this.pipeline(`/candidate/${candidateId}/messages`), dto);
    }

    // ── WhatsApp templates ──
    private whatsapp = (path = '') => `${API_BASE}/RecruitmentWhatsApp${path}`;

    getWhatsAppTemplates(): Observable<Envelope<WhatsAppTemplateInfo>> {
        return this.http.get<Envelope<WhatsAppTemplateInfo>>(this.whatsapp('/templates'));
    }
    getWhatsAppTemplateStatus(): Observable<Envelope<WhatsAppTemplateInfo>> {
        return this.http.get<Envelope<WhatsAppTemplateInfo>>(this.whatsapp('/templates/status'));
    }
    submitWhatsAppTemplates(): Observable<Envelope<WhatsAppTemplateInfo>> {
        return this.http.post<Envelope<WhatsAppTemplateInfo>>(this.whatsapp('/templates/submit'), {});
    }
}
