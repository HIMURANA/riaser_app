import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';

export interface NoticeItem {
    id: number;
    title: string;
    content: string;
    priority: number; // 0 = Normal, 1 = Important, 2 = Urgent
    activeFrom?: number | null;
    activeTo?: number | null;
    isActive: boolean;
    isPinned: boolean;
    attachmentUrl?: string | null;
    attachmentName?: string | null;
    attachmentType?: string | null; // "image" | "document"
    viewCount: number;
    createdAt: number;
    createdBy: number;
    authorName?: string;
}

@Injectable({
    providedIn: 'root'
})
export class NoticeService {
    private http = inject(HttpClient);
    private baseUrl = `${environment.apiBaseUrl}/notice`;

    getActiveNotices(): Observable<{ success: boolean; data: NoticeItem[] }> {
        return this.http.get<{ success: boolean; data: NoticeItem[] }>(`${this.baseUrl}/active`);
    }

    getAllNotices(): Observable<{ success: boolean; data: NoticeItem[] }> {
        return this.http.get<{ success: boolean; data: NoticeItem[] }>(`${this.baseUrl}/all`);
    }

    getNoticeById(id: number): Observable<{ success: boolean; data: NoticeItem }> {
        return this.http.get<{ success: boolean; data: NoticeItem }>(`${this.baseUrl}/${id}`);
    }

    createNotice(payload: Partial<NoticeItem>): Observable<any> {
        return this.http.post(`${this.baseUrl}/create`, payload);
    }

    updateNotice(id: number, payload: Partial<NoticeItem>): Observable<any> {
        return this.http.put(`${this.baseUrl}/update/${id}`, payload);
    }

    toggleStatus(id: number): Observable<any> {
        return this.http.put(`${this.baseUrl}/toggle-status/${id}`, {});
    }

    deleteNotice(id: number): Observable<any> {
        return this.http.delete(`${this.baseUrl}/delete/${id}`);
    }

    uploadAttachment(file: File): Observable<{ success: boolean; data: { url: string; name: string; type: string } }> {
        const formData = new FormData();
        formData.append('file', file);
        return this.http.post<{ success: boolean; data: { url: string; name: string; type: string } }>(`${this.baseUrl}/upload-attachment`, formData);
    }

    getAttachmentFullUrl(path?: string | null): string {
        if (!path) return '';
        if (path.startsWith('http')) return path;
        const rootUrl = environment.apiBaseUrl.replace('/api', '');
        return `${rootUrl}/uploads/${path}`;
    }
}
