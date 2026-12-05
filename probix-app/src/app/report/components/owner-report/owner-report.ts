import { CommonModule } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TableModule } from 'primeng/table';
import { TooltipModule } from 'primeng/tooltip';

import { environment } from '@/environments/environment';
import { ManagementReportService } from '@/report/services/management-report.service';
import { MenuStore } from '@/store/user/menu.store';
import { OwnerReportData } from '@/report/models/owner-report.model';
import { DurationMinutesPipe } from '@/shared/pipes/duration-minutes.pipe';

type Preset = 'month' | 'last30' | 'last7' | 'custom';

const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const ymd = (d: Date) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

/**
 * Owner acquisition report: owners who want to list a property (website seller form and "Owners" Facebook ads),
 * followed from first call to property added, per source, per ad, per call-center person and per product person.
 */
@Component({
    selector: 'app-owner-report',
    imports: [CommonModule, FormsModule, ButtonModule, DatePickerModule, MessageModule, SelectModule, SkeletonModule, TableModule, TooltipModule, DurationMinutesPipe],
    templateUrl: './owner-report.html'
})
export class OwnerReport implements OnInit {
    private http = inject(HttpClient);
    private router = inject(Router);
    private mgmtReport = inject(ManagementReportService);
    private mgmtMenu = inject(MenuStore);
    canExportPdf = computed(() => this.mgmtMenu.hasPermission('management_report', 'read'));
    exportingPdf = signal(false);

    today = startOfDay(new Date());
    preset = signal<Preset>('month');
    custom = signal<Date[] | null>(null);
    source = signal('');
    sourceOptions = [
        { label: 'All sources', value: '' },
        { label: 'Website', value: 'Website' },
        { label: 'Facebook ads', value: 'MetaAd' }
    ];
    presets: { key: Preset; label: string }[] = [
        { key: 'month', label: 'This month' },
        { key: 'last30', label: 'Last 30 days' },
        { key: 'last7', label: 'Last 7 days' },
        { key: 'custom', label: 'Custom' }
    ];

    data = signal<OwnerReportData | null>(null);
    loading = signal(true);
    error = signal<string | null>(null);

    range = computed<{ from: Date; to: Date } | null>(() => {
        const t = this.today;
        switch (this.preset()) {
            case 'last7':
                return { from: new Date(t.getFullYear(), t.getMonth(), t.getDate() - 6), to: t };
            case 'last30':
                return { from: new Date(t.getFullYear(), t.getMonth(), t.getDate() - 29), to: t };
            case 'custom': {
                const c = this.custom();
                return c?.[0] && c[1] ? { from: startOfDay(c[0]), to: startOfDay(c[1]) > t ? t : startOfDay(c[1]) } : null;
            }
            default:
                return { from: new Date(t.getFullYear(), t.getMonth(), 1), to: t };
        }
    });

    funnelWidth = (n: number) => {
        const top = this.data()?.funnel[0]?.reached || 0;
        return top > 0 ? Math.max(4, Math.round((n / top) * 100)) : 0;
    };
    pct = (a: number, b: number) => (b > 0 ? Math.round((a / b) * 100) + '%' : '-');
    maxTrend = computed(() => Math.max(1, ...(this.data()?.trend ?? []).map((t) => Math.max(t.received, t.added))));

    ngOnInit(): void {
        this.load();
    }

    setPreset(p: Preset) {
        this.preset.set(p);
        if (p !== 'custom') this.load();
    }

    load() {
        const r = this.range();
        if (!r) return;
        this.loading.set(true);
        this.error.set(null);
        let params = new HttpParams().set('fromDate', ymd(r.from)).set('toDate', ymd(r.to));
        if (this.source()) params = params.set('source', this.source());
        this.http.get<{ success: boolean; data?: OwnerReportData; message?: string }>(`${environment.apiBaseUrl}/owner-report`, { params }).subscribe({
            next: (res) => {
                if (res.success && res.data) this.data.set(res.data);
                else this.error.set(res.message || 'Could not load the report.');
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(err?.status === 403 ? "You don't have permission to view this report." : err?.error?.message || 'Could not load the report.');
                this.loading.set(false);
            }
        });
    }

    exportPdf() {
        const r = this.range();
        this.mgmtReport.exportModule('owners', r?.from ?? null, r?.to ?? null, (b) => this.exportingPdf.set(b));
    }

    openOwner(id: number) {
        this.router.navigate(['/product/submission-follow-up'], { queryParams: { open: id } });
    }
}
