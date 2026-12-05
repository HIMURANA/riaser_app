import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageModule } from 'primeng/message';
import { MultiSelectModule } from 'primeng/multiselect';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';

import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ToggleSwitchModule } from 'primeng/toggleswitch';

import { MasterDataStore } from '@/store/master/master-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { MANAGEMENT_REPORT_SECTIONS, ManagementReportData, ManagementReportQuery, ManagementSchedule, ReportPeriodKey, ReportSection, TileTone } from '../../models/management-report.model';
import { ManagementReportService } from '../../services/management-report.service';

const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const ymd = (d: Date) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

/**
 * Management report: daily, weekly, monthly or custom-range overview of sales, cost, marketing against leads, attendance,
 * leave, data collectors, customer care and every employee, with a PDF for the whole report or for one section.
 */
@Component({
    selector: 'app-management-report',
    imports: [CommonModule, FormsModule, ButtonModule, DatePickerModule, DialogModule, InputTextModule, MessageModule, MultiSelectModule, SelectModule, SkeletonModule, ToggleSwitchModule],
    templateUrl: './management-report.html'
})
export class ManagementReport implements OnInit {
    private api = inject(ManagementReportService);
    private masterData = inject(MasterDataStore);

    today = startOfDay(new Date());
    period = signal<ReportPeriodKey>('monthly');
    /** Day for daily, last day for weekly, any day of the month for monthly. */
    day = signal<Date>(this.today);
    range = signal<Date[] | null>(null);
    branchId = signal<number | null>(null);
    selected = signal<string[]>(MANAGEMENT_REPORT_SECTIONS.map((s) => s.key));
    active = signal('summary');

    periods: { key: ReportPeriodKey; label: string }[] = [
        { key: 'daily', label: 'Daily' },
        { key: 'weekly', label: 'Weekly' },
        { key: 'monthly', label: 'Monthly' },
        { key: 'custom', label: 'Custom dates' }
    ];
    sectionOptions = MANAGEMENT_REPORT_SECTIONS;
    branchOptions = computed(() => [{ label: 'All branches', value: null as number | null }, ...this.masterData.items().branches.map((b) => ({ label: b.name ?? `Branch ${b.id}`, value: b.id as number | null }))]);

    data = signal<ManagementReportData | null>(null);
    loading = signal(false);
    error = signal<string | null>(null);
    downloading = signal<string | null>(null);

    /** Query for the API, or null while a custom range is half picked. */
    query = computed<ManagementReportQuery | null>(() => {
        const p = this.period();
        const base = { period: p, branchId: this.branchId() };
        switch (p) {
            case 'daily':
                return { ...base, fromDate: ymd(this.day()) };
            case 'weekly':
                return { ...base, toDate: ymd(this.day()) };
            case 'monthly':
                return { ...base, fromDate: ymd(new Date(this.day().getFullYear(), this.day().getMonth(), 1)) };
            default: {
                const r = this.range();
                return r?.[0] && r[1] ? { ...base, fromDate: ymd(r[0]), toDate: ymd(startOfDay(r[1]) > this.today ? this.today : r[1]) } : null;
            }
        }
    });

    visibleSections = computed(() => this.data()?.sections ?? []);
    current = computed<ReportSection | null>(() => {
        const list = this.visibleSections();
        return list.find((s) => s.key === this.active()) ?? list[0] ?? null;
    });

    ngOnInit(): void {
        this.load();
    }

    setPeriod(p: ReportPeriodKey): void {
        this.period.set(p);
        this.load();
    }

    setDay(d: Date | null): void {
        if (!d) return;
        this.day.set(startOfDay(d));
        this.load();
    }

    setRange(r: Date[] | null): void {
        this.range.set(r);
        if (r?.[0] && r[1]) this.load();
    }

    setBranch(id: number | null): void {
        this.branchId.set(id);
        this.load();
    }

    setSections(keys: string[]): void {
        // the executive summary is always part of the report
        this.selected.set(keys.includes('summary') ? keys : ['summary', ...keys]);
        this.load();
    }

    load(): void {
        const q = this.query();
        if (!q) return;
        this.loading.set(true);
        this.error.set(null);
        this.api.preview({ ...q, sections: this.selected() }).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.data.set(res.data);
                    if (!res.data.sections.some((s) => s.key === this.active())) this.active.set('summary');
                } else {
                    this.error.set(res.message || 'Could not load the report.');
                }
                this.loading.set(false);
            },
            error: async (err: unknown) => {
                this.error.set(await this.api.errorMessage(err));
                this.loading.set(false);
            }
        });
    }

    /** `module` empty = the full report with the chosen sections; otherwise just that section. */
    download(module?: string): void {
        const q = this.query();
        if (!q || this.downloading()) return;
        this.downloading.set(module ?? 'all');
        this.api.pdf({ ...q, sections: this.selected() }, module).subscribe({
            next: (blob) => {
                const d = this.data();
                const from = d?.from?.slice(0, 10) ?? '';
                const to = d?.to?.slice(0, 10) ?? '';
                this.api.save(blob, `${module ?? 'Management'}_Report_${q.period}_${from}${from !== to ? '_to_' + to : ''}.pdf`);
                this.downloading.set(null);
            },
            error: async (err: unknown) => {
                this.error.set(await this.api.errorMessage(err));
                this.downloading.set(null);
            }
        });
    }

    // ---------------------------------------------------------------- WhatsApp delivery schedule

    private menu = inject(MenuStore);
    /** Changing the schedule needs Write on the management report key. */
    canSchedule = computed(() => this.menu.hasPermission('management_report', 'write'));
    scheduleOpen = signal(false);
    schedule = signal<ManagementSchedule | null>(null);
    scheduleBusy = signal(false);
    scheduleMessage = signal<{ severity: 'success' | 'error'; text: string } | null>(null);
    hourOptions = Array.from({ length: 24 }, (_, h) => ({ label: `${String(h % 12 === 0 ? 12 : h % 12).padStart(2, '0')}:00 ${h < 12 ? 'AM' : 'PM'}`, value: h }));
    weekdayOptions = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'].map((label, value) => ({ label, value }));

    openSchedule(): void {
        this.scheduleMessage.set(null);
        this.scheduleOpen.set(true);
        this.scheduleBusy.set(true);
        this.api.getSchedule().subscribe({
            next: (res) => {
                this.schedule.set(res.data ?? null);
                this.scheduleBusy.set(false);
            },
            error: async (err: unknown) => {
                this.scheduleMessage.set({ severity: 'error', text: await this.api.errorMessage(err) });
                this.scheduleBusy.set(false);
            }
        });
    }

    patchSchedule(patch: Partial<ManagementSchedule>): void {
        const s = this.schedule();
        if (s) this.schedule.set({ ...s, ...patch });
    }

    saveSchedule(): void {
        const s = this.schedule();
        if (!s) return;
        this.scheduleBusy.set(true);
        this.scheduleMessage.set(null);
        this.api.saveSchedule(s).subscribe({
            next: (res) => {
                this.scheduleMessage.set(res.success ? { severity: 'success', text: res.message || 'Saved.' } : { severity: 'error', text: res.message || 'Could not save.' });
                this.scheduleBusy.set(false);
            },
            error: async (err: unknown) => {
                this.scheduleMessage.set({ severity: 'error', text: await this.api.errorMessage(err) });
                this.scheduleBusy.set(false);
            }
        });
    }

    /** Sends yesterday's daily report to the saved numbers, as a test of the numbers and the WhatsApp template. */
    sendTest(): void {
        const y = new Date(this.today);
        y.setDate(y.getDate() - 1);
        this.scheduleBusy.set(true);
        this.scheduleMessage.set(null);
        this.api.sendNow({ period: 'daily', fromDate: ymd(y) }).subscribe({
            next: (res) => {
                this.scheduleMessage.set({ severity: res.success ? 'success' : 'error', text: res.message || (res.success ? 'Sent.' : 'Nothing was sent.') });
                this.scheduleBusy.set(false);
            },
            error: async (err: unknown) => {
                this.scheduleMessage.set({ severity: 'error', text: await this.api.errorMessage(err) });
                this.scheduleBusy.set(false);
            }
        });
    }

    toneClasses(tone: TileTone): string {
        switch (tone) {
            case 'good':
                return 'bg-green-50 dark:bg-green-950/30 text-green-700 dark:text-green-400';
            case 'warn':
                return 'bg-amber-50 dark:bg-amber-950/30 text-amber-700 dark:text-amber-400';
            case 'bad':
                return 'bg-red-50 dark:bg-red-950/30 text-red-700 dark:text-red-400';
            default:
                return 'bg-surface-50 dark:bg-surface-800 text-surface-900 dark:text-surface-0';
        }
    }

    cellClass(value: string): string {
        switch (value) {
            case 'Absent':
                return 'text-red-600 font-semibold';
            case 'Late':
                return 'text-amber-600 font-semibold';
            case 'On time':
                return 'text-green-600 font-semibold';
            case 'On leave':
                return 'text-sky-600 font-semibold';
            default:
                return '';
        }
    }
}
