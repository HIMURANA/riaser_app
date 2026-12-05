import { environment } from '@/environments/environment';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { MessageService } from 'primeng/api';
import { Observable } from 'rxjs';
import { ApiResult, ManagementReportQuery, ManagementReportResponse, ManagementSchedule } from '../models/management-report.model';

@Injectable({ providedIn: 'root' })
export class ManagementReportService {
    private http = inject(HttpClient);
    private toast = inject(MessageService);
    private url = `${environment.apiBaseUrl}/management-report`;

    private params(q: ManagementReportQuery, withSections: boolean): HttpParams {
        let p = new HttpParams().set('period', q.period);
        if (q.fromDate) p = p.set('fromDate', q.fromDate);
        if (q.toDate) p = p.set('toDate', q.toDate);
        if (q.branchId) p = p.set('branchId', q.branchId);
        if (withSections && q.sections?.length) p = p.set('sections', q.sections.join(','));
        return p;
    }

    preview(q: ManagementReportQuery): Observable<ManagementReportResponse> {
        return this.http.get<ManagementReportResponse>(this.url, { params: this.params(q, true) });
    }

    getSchedule(): Observable<ApiResult<ManagementSchedule>> {
        return this.http.get<ApiResult<ManagementSchedule>>(`${this.url}/schedule`);
    }

    saveSchedule(schedule: ManagementSchedule): Observable<ApiResult> {
        return this.http.put<ApiResult>(`${this.url}/schedule`, schedule);
    }

    /** Sends the report for the period to the configured WhatsApp numbers now. */
    sendNow(q: ManagementReportQuery): Observable<ApiResult> {
        return this.http.post<ApiResult>(`${this.url}/send-now`, null, { params: this.params(q, false) });
    }

    /** The consolidated PDF (all or the chosen sections), or the PDF of one module when `module` is given. */
    pdf(q: ManagementReportQuery, module?: string): Observable<Blob> {
        const path = module ? `${this.url}/pdf/${encodeURIComponent(module)}` : `${this.url}/pdf`;
        return this.http.get(path, { params: this.params(q, !module), responseType: 'blob' });
    }

    /** A failed blob request carries its JSON error as a Blob; this reads the message out of it. */
    async errorMessage(err: unknown): Promise<string> {
        if (err instanceof HttpErrorResponse) {
            if (err.status === 403) return "You don't have permission to view the management report.";
            if (err.error instanceof Blob) {
                try {
                    const parsed = JSON.parse(await err.error.text()) as { message?: string };
                    if (parsed.message) return parsed.message;
                } catch {
                    /* not JSON: fall through */
                }
            } else if (err.error && typeof err.error === 'object' && 'message' in err.error) {
                return String((err.error as { message: unknown }).message);
            }
        }
        return 'Something went wrong. Please try again.';
    }

    /**
     * One-click PDF of a single module for the dates a report screen is showing (used by the Export PDF buttons on the existing reports).
     * Errors are shown as a toast. `busy` is called with true while the download runs, false when it ends.
     */
    exportModule(module: string, from: Date | null, to: Date | null, busy: (b: boolean) => void): void {
        if (!from || !to) return;
        const ymd = (d: Date) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
        const today = new Date();
        const end = to > today ? today : to;
        busy(true);
        this.pdf({ period: 'custom', fromDate: ymd(from), toDate: ymd(end) }, module).subscribe({
            next: (blob) => {
                this.save(blob, `${module}_Report_${ymd(from)}${ymd(from) !== ymd(end) ? '_to_' + ymd(end) : ''}.pdf`);
                busy(false);
            },
            error: async (err: unknown) => {
                this.toast.add({ severity: 'error', summary: 'PDF export failed', detail: await this.errorMessage(err), life: 6000 });
                busy(false);
            }
        });
    }

    save(blob: Blob, fileName: string): void {
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        a.remove();
        window.URL.revokeObjectURL(url);
    }
}
