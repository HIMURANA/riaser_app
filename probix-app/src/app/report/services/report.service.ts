import { environment } from '@/environments/environment';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import dayjs from 'dayjs';

export interface FollowUpReportData {
    user: string;
    branchId: number;
    reportDate: string | null;
    call: number;
    meeting: number;
    visit: number;
    pictureVideo: number;
    other: number;
    overdue: number;
}

export interface DataEntryReportData {
    user: string;
    branchId: number;
    reportDate: string | null;
    totalEntry: number;
}

@Injectable({
    providedIn: 'root'
})
export class ReportService {
    private apiUrl = environment.apiBaseUrl + '/Report';

    constructor(private http: HttpClient) {}

    private buildParams(filter?: any): HttpParams {
        let params = new HttpParams();
        if (filter) {
            if (filter.branchId) {
                params = params.set('branchId', filter.branchId.toString());
            }
            if (filter.userId) {
                params = params.set('userId', filter.userId.toString());
            }
            if (filter.startDate) {
                params = params.set('fromDate', dayjs(filter.startDate).format('YYYY-MM-DD'));
            }
            if (filter.endDate) {
                params = params.set('toDate', dayjs(filter.endDate).format('YYYY-MM-DD'));
            }
        }
        return params;
    }

    getProductFollowUpReport(filter?: any): Observable<FollowUpReportData[]> {
        return this.http.get<FollowUpReportData[]>(`${this.apiUrl}/product-follow-up`, { params: this.buildParams(filter) });
    }

    getLeadFollowUpReport(filter?: any): Observable<FollowUpReportData[]> {
        return this.http.get<FollowUpReportData[]>(`${this.apiUrl}/lead-follow-up`, { params: this.buildParams(filter) });
    }

    getDataEntryReport(filter?: any): Observable<DataEntryReportData[]> {
        return this.http.get<DataEntryReportData[]>(`${this.apiUrl}/data-entry`, { params: this.buildParams(filter) });
    }

    getLeadEntryReport(filter?: any): Observable<DataEntryReportData[]> {
        return this.http.get<DataEntryReportData[]>(`${this.apiUrl}/lead-entry`, { params: this.buildParams(filter) });
    }
}
