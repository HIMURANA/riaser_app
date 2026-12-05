import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import { AdQueryDetail, AdQueryStage, AdQueryUserRef } from '../models/ad-query.model';

const API_BASE = environment.apiBaseUrl;

/** Lead-form queries for the call center. Reads use httpResource + the URL builders; writes return the refreshed detail. */
@Injectable({ providedIn: 'root' })
export class AdQueryService {
    private http = inject(HttpClient);

    url = (path = '') => `${API_BASE}/ad-queries${path ? `/${path}` : ''}`;

    listUrl(q: {
        view: string; mine: boolean; search?: string; page: number; pageSize: number;
        assigneeId?: number | null; campaignId?: number | null; source?: number | null; from?: number | null; to?: number | null;
    }): string {
        const params = new URLSearchParams({ view: q.view, page: String(q.page), pageSize: String(q.pageSize) });
        if (q.mine) params.set('mine', 'true');
        if (q.assigneeId) params.set('assigneeId', String(q.assigneeId));
        if (q.campaignId) params.set('campaignId', String(q.campaignId));
        if (q.source) params.set('source', String(q.source));
        if (q.from) params.set('from', String(q.from));
        if (q.to) params.set('to', String(q.to));
        if (q.search?.trim()) params.set('search', q.search.trim());
        return this.url() + `?${params.toString()}`;
    }

    detailUrl = (id: number) => this.url(String(id));
    assigneesUrl = () => this.url('assignees');
    relatedUrl = (id: number) => this.url(`${id}/related`);

    private post(id: number, action: string, body: object) {
        return this.http.post<ApiResponse<AdQueryDetail>>(this.url(`${id}/${action}`), body);
    }

    call(id: number, note: string | null, nextFollowUpAt: number | null) {
        return this.post(id, 'call', { note, nextFollowUpAt });
    }

    note(id: number, note: string) {
        return this.post(id, 'note', { note });
    }

    schedule(id: number, nextFollowUpAt: number, note: string | null) {
        return this.post(id, 'schedule', { nextFollowUpAt, note });
    }

    classify(id: number, stage: AdQueryStage, note: string | null) {
        return this.post(id, 'classify', { stage, note });
    }

    junk(id: number, reason: string) {
        return this.post(id, 'junk', { reason });
    }

    /** Closes the query as a duplicate of the earlier query / existing lead with the same phone. */
    markDuplicate(id: number) {
        return this.post(id, 'mark-duplicate', {});
    }

    reopen(id: number) {
        return this.post(id, 'reopen', {});
    }

    assign(id: number, assigneeId: number) {
        return this.post(id, 'assign', { assigneeId });
    }

    /** Moves several queries to one person; the ones that person already follows up are skipped. */
    assignMany(ids: number[], assigneeId: number) {
        return this.http.post<ApiResponse<{ moved: number }>>(this.url('assign-many'), { ids, assigneeId });
    }

    convert(id: number, salesPersonId: number, note: string | null) {
        return this.post(id, 'convert', { salesPersonId, note });
    }

    /** Optional voice note for the sales person, sent after the lead is made (stored on that lead). */
    uploadVoiceNote(id: number, voice: Blob) {
        const ext = voice.type.includes('mp4') ? 'm4a' : voice.type.includes('ogg') ? 'ogg' : voice.type.includes('mpeg') ? 'mp3' : voice.type.includes('wav') ? 'wav' : 'webm';
        const form = new FormData();
        form.append('file', voice, voice instanceof File ? voice.name : `voice-note.${ext}`);
        return this.http.post<ApiResponse<{ leadId: number }>>(this.url(`${id}/voice-note`), form);
    }

    /** Several people allowed: a new query goes to the least busy of them. Empty list = everyone who works queries. */
    setCampaignFollowUpPeople(campaignId: number, assigneeIds: number[]) {
        return this.http.post<ApiResponse<{ id: number; queryAssigneeIds?: number[] }>>(
            this.url(`campaign/${campaignId}/follow-up-person`), { assigneeIds });
    }

    /** 1 = buyers (form queries -> lead), 2 = owners who want to list a property (Owner Follow-up -> onboarding). Affects forms filled from now on. */
    setCampaignLeadGoal(campaignId: number, goal: number) {
        return this.http.post<ApiResponse<{ id: number; leadGoal: number }>>(this.url(`campaign/${campaignId}/lead-goal`), { goal });
    }

    /** Purpose 0 = clear. What a lead made from this ad's queries is (SEO chooses; never guessed). */
    setCampaignLeadType(campaignId: number, purpose: number, propertyTypeId: number, areaId: number) {
        return this.http.post<ApiResponse<any>>(this.url(`campaign/${campaignId}/lead-type`), { purpose, propertyTypeId, areaId });
    }

    assignees() {
        return this.http.get<ApiResponse<AdQueryUserRef[]>>(this.assigneesUrl());
    }

    /** URL for the query follow-up panel endpoint (for httpResource). */
    followUpsPanelUrl(params: {
        queue?: 'new' | 'today' | 'overdue' | 'tomorrow' | 'all';
        range?: 'today' | 'tomorrow' | 'all';
        overdue?: boolean;
        assigneeId?: number | null;
        search?: string | null;
    }): string {
        const q = new URLSearchParams();
        if (params.queue) q.set('queue', params.queue);
        else if (params.range) q.set('range', params.range);
        if (params.overdue) q.set('overdue', 'true');
        if (params.assigneeId) q.set('assigneeId', String(params.assigneeId));
        if (params.search?.trim()) q.set('search', params.search.trim());
        return this.url('follow-ups') + `?${q.toString()}`;
    }

    /** GET query follow-up panel items (Observable). */
    getFollowUpsPanel(params: { queue?: 'new' | 'today' | 'overdue' | 'tomorrow' | 'all'; range?: 'today' | 'tomorrow' | 'all'; overdue?: boolean; assigneeId?: number | null; search?: string | null }) {
        return this.http.get<ApiResponse<any[]>>(this.followUpsPanelUrl(params));
    }

    /** The number on every follow-up tab: { new, overdue, today, tomorrow, all }. */
    getFollowUpsPanelCounts(params: { assigneeId?: number | null; search?: string | null }) {
        const q = new URLSearchParams();
        if (params.assigneeId) q.set('assigneeId', String(params.assigneeId));
        if (params.search?.trim()) q.set('search', params.search.trim());
        return this.http.get<ApiResponse<Record<string, number>>>(this.url('follow-ups/counts') + `?${q.toString()}`);
    }
}

