import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { LeaveBalance, LeaveBalanceDetails, LeaveCreateRequest, LeaveRecord } from '../models/leave.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class LeaveService {
    constructor(private http: HttpClient) {}

    // ── Leave Types ──────────────────────────────────────────
    getLeaveTypes(): Observable<{ success: boolean; data: any[] }> {
        return this.http.get<{ success: boolean; data: any[] }>(`${API_BASE}/LeaveType`);
    }

    // ── Leave Requests ───────────────────────────────────────
    getLeaves(userId: number): Observable<{ success: boolean; data: LeaveRecord[] }> {
        return this.http.get<{ success: boolean; data: LeaveRecord[] }>(`${API_BASE}/Leave?userId=${userId}`);
    }

    getAllLeaves(): Observable<{ success: boolean; data: LeaveRecord[] }> {
        return this.http.get<{ success: boolean; data: LeaveRecord[] }>(`${API_BASE}/Leave/All`);
    }

    createLeave(dto: LeaveCreateRequest): Observable<{ success: boolean; data?: LeaveRecord; message?: string }> {
        return this.http.post<{ success: boolean; data?: LeaveRecord; message?: string }>(`${API_BASE}/Leave`, dto);
    }

    uploadAttachment(file: File): Observable<{ success: boolean; data?: { url: string; name: string }; message?: string }> {
        const formData = new FormData();
        formData.append('file', file);
        return this.http.post<{ success: boolean; data?: { url: string; name: string }; message?: string }>(`${API_BASE}/Leave/upload-attachment`, formData);
    }

    cancelLeave(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(`${API_BASE}/Leave/${id}`);
    }

    approveLeave(id: number, note?: string): Observable<{ success: boolean; data?: LeaveRecord; message?: string }> {
        return this.http.put<{ success: boolean; data?: LeaveRecord; message?: string }>(`${API_BASE}/Leave/${id}/approve`, { note });
    }

    rejectLeave(id: number, note?: string): Observable<{ success: boolean; data?: LeaveRecord; message?: string }> {
        return this.http.put<{ success: boolean; data?: LeaveRecord; message?: string }>(`${API_BASE}/Leave/${id}/reject`, { note });
    }

    // ── Assign Responsibilities To — delegate review flow ────
    getPendingReviews(userId: number): Observable<{ success: boolean; data: LeaveRecord[] }> {
        return this.http.get<{ success: boolean; data: LeaveRecord[] }>(`${API_BASE}/Leave/PendingReview?userId=${userId}`);
    }

    acceptReview(id: number, note?: string): Observable<{ success: boolean; data?: LeaveRecord; message?: string }> {
        return this.http.put<{ success: boolean; data?: LeaveRecord; message?: string }>(`${API_BASE}/Leave/${id}/review/accept`, { note });
    }

    rejectReview(id: number, note?: string): Observable<{ success: boolean; data?: LeaveRecord; message?: string }> {
        return this.http.put<{ success: boolean; data?: LeaveRecord; message?: string }>(`${API_BASE}/Leave/${id}/review/reject`, { note });
    }

    // ── Leave Balance ────────────────────────────────────────
    /** Everything behind one balance card: how it is made up, each leave taken, and (roster) the duty days + monthly ledger. */
    getBalanceDetails(userId: number, leaveTypeId: number, year?: number): Observable<{ success: boolean; data: LeaveBalanceDetails; message?: string }> {
        const q = year ? `&year=${year}` : '';
        return this.http.get<{ success: boolean; data: LeaveBalanceDetails; message?: string }>(`${API_BASE}/LeaveBalance/details?userId=${userId}&leaveTypeId=${leaveTypeId}${q}`);
    }

    getBalance(userId: number): Observable<{ success: boolean; data: LeaveBalance[]; year?: number; period_start?: string; period_end?: string }> {
        return this.http.get<{ success: boolean; data: LeaveBalance[]; year?: number; period_start?: string; period_end?: string }>(`${API_BASE}/LeaveBalance?userId=${userId}`);
    }
}
