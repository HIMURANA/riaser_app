import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ClockInRequestDto, ClockOutRequestDto, PunchRequestDto, TimeClockSettingsDto, HolidayRequest, HolidayResponse, EmployeeAttendanceSummary } from './models/time-clock.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class TimeClockService {
    apiUrl = (path: string) => `${API_BASE}/timeClock/${path}`;
    requestApiUrl = (path: string) => `${API_BASE}/ManualPunchRequest/${path}`;

    constructor(private http: HttpClient) {}

    // ── Time Clock Settings ──────────────────────────────────────
    getTimeClockSettings(): Observable<{ success: boolean; data: any }> {
        return this.http.get<{ success: boolean; data: any }>(`${API_BASE}/timeclock/settings`);
    }

    updateTimeClockSettings(dto: TimeClockSettingsDto): Observable<{ success: boolean; data?: any; message?: string }> {
        return this.http.patch<{ success: boolean; data?: any; message?: string }>(`${API_BASE}/timeclock/settings`, dto);
    }

    // ── Punch Operations ─────────────────────────────────────────
    preClockIn(): Observable<any> {
        return this.http.put<any>(`${API_BASE}/timeclock/pre-clockIn`, {});
    }

    clockIn(dto: ClockInRequestDto): Observable<any> {
        return this.http.put<any>(`${API_BASE}/timeclock/clockIn`, dto);
    }

    clockOut(dto: ClockOutRequestDto): Observable<any> {
        return this.http.put<any>(`${API_BASE}/timeclock/clockOut`, dto);
    }

    breakIn(dto: { timeClockId: number }): Observable<any> {
        return this.http.put<any>(`${API_BASE}/timeclock/break`, dto);
    }

    breakOut(dto: { id: number }): Observable<any> {
        return this.http.patch<any>(`${API_BASE}/timeclock/break`, dto);
    }

    // ── HR Overview & Attendance ─────────────────────────────────
    getHrOverview(startDate: number, endDate: number): Observable<any> {
        return this.http.get<any>(`${API_BASE}/timeclock/hr-overview?startDate=${startDate}&endDate=${endDate}`);
    }

    getAttendanceByUser(userId: number): Observable<any> {
        return this.http.get<any>(`${this.apiUrl(`user/${userId}`)}`);
    }

    /** HR correction: create/update a user's punch-in/out for a given local calendar day. */
    editAttendance(userId: number, dateMs: number, dto: { clock_start_time?: number | null; clock_end_time?: number | null; day_start?: number; day_end?: number; reason?: string | null }): Observable<any> {
        return this.http.patch<any>(`${this.apiUrl(`user/${userId}/day/${dateMs}`)}`, dto);
    }

    getAttendanceEditHistory(timeClockId: number): Observable<any> {
        return this.http.get<any>(`${this.apiUrl(`${timeClockId}/edit-history`)}`);
    }

    // ── Attendance Report ─────────────────────────────────────────
    /** Payroll-grade monthly summary (present/absent/paid-leave/late/early-exit) for the Attendance Report screen. */
    getMonthlySummary(month: number, year: number, filters?: { branchId?: number | null; departmentId?: number | null; userId?: number | null }): Observable<{ success: boolean; data: EmployeeAttendanceSummary[]; message?: string }> {
        let params = `month=${month}&year=${year}`;
        if (filters?.branchId) params += `&branchId=${filters.branchId}`;
        if (filters?.departmentId) params += `&departmentId=${filters.departmentId}`;
        if (filters?.userId) params += `&userId=${filters.userId}`;
        return this.http.get<{ success: boolean; data: EmployeeAttendanceSummary[]; message?: string }>(`${API_BASE}/AttendanceReport/monthly-summary?${params}`);
    }

    // ── Manual Punch Requests ────────────────────────────────────
    submitPunchRequest(dto: PunchRequestDto): Observable<any> {
        return this.http.post<any>(`${API_BASE}/ManualPunchRequest/request`, dto);
    }

    getAllPunchRequests(): Observable<any> {
        return this.http.get<any>(`${API_BASE}/ManualPunchRequest/all-pending`);
    }

    getAllPendingRequests(): Observable<any> {
        return this.getAllPunchRequests();
    }

    approvePunchRequest(id: number): Observable<any> {
        return this.http.post<any>(`${API_BASE}/ManualPunchRequest/${id}/approve`, {});
    }
    approveRequest(id: number): Observable<any> {
        return this.approvePunchRequest(id);
    }

    rejectPunchRequest(id: number): Observable<any> {
        return this.http.post<any>(`${API_BASE}/ManualPunchRequest/${id}/reject`, {});
    }
    rejectRequest(id: number): Observable<any> {
        return this.rejectPunchRequest(id);
    }

    // ── Holidays ─────────────────────────────────────────────────

    /** Get all holidays for a given year (including recurring). */
    getHolidays(year?: number): Observable<{ success: boolean; data: HolidayResponse[] }> {
        const params = year ? `?year=${year}` : '';
        return this.http.get<{ success: boolean; data: HolidayResponse[] }>(`${API_BASE}/Holiday${params}`);
    }

    /** Get flat list of Unix ms timestamps for all holiday dates in a year. */
    getHolidayDates(year?: number): Observable<{ success: boolean; data: number[] }> {
        const params = year ? `?year=${year}` : '';
        return this.http.get<{ success: boolean; data: number[] }>(`${API_BASE}/Holiday/dates${params}`);
    }

    createHoliday(dto: HolidayRequest): Observable<{ success: boolean; data?: HolidayResponse; message?: string }> {
        return this.http.post<{ success: boolean; data?: HolidayResponse; message?: string }>(`${API_BASE}/Holiday`, dto);
    }

    updateHoliday(id: number, dto: HolidayRequest): Observable<{ success: boolean; data?: HolidayResponse; message?: string }> {
        return this.http.put<{ success: boolean; data?: HolidayResponse; message?: string }>(`${API_BASE}/Holiday/${id}`, dto);
    }

    deleteHoliday(id: number): Observable<{ success: boolean; message?: string }> {
        return this.http.delete<{ success: boolean; message?: string }>(`${API_BASE}/Holiday/${id}`);
    }

    // ── WhatsApp Report Settings ──────────────────────────────────
    getWhatsAppReportSettings(): Observable<{ success: boolean; data: any }> {
        return this.http.get<{ success: boolean; data: any }>(`${API_BASE}/WhatsAppReport/settings`);
    }

    updateWhatsAppReportSettings(dto: any): Observable<{ success: boolean; data?: any; message?: string }> {
        return this.http.patch<{ success: boolean; data?: any; message?: string }>(`${API_BASE}/WhatsAppReport/settings`, dto);
    }

    /**
     * Triggers the WhatsApp attendance summary report immediately.
     */
    triggerWhatsAppReport(): Observable<{ success: boolean; message?: string }> {
        return this.http.post<{ success: boolean; message?: string }>(`${API_BASE}/WhatsAppReport/send-now`, {});
    }
}
