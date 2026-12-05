import { environment } from '@/environments/environment';
import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';

const API_BASE = environment.apiBaseUrl;

/**
 * The weekday a "running week" starts on: the day right after the company's weekly off days end
 * (Time Clock Settings → Weekly Off Days), never a hard-coded Monday.
 * Weekend = Friday only -> the week starts on Saturday. Weekend = Friday + Saturday -> it starts on Sunday.
 * 0 = Sunday ... 6 = Saturday.
 */
export function weekStartDow(offDays: number[] | null | undefined): number {
    const off = offDays && offDays.length ? offDays : [5]; // Friday, the same fallback the attendance sheet uses
    const set = new Set(off);
    for (const d of off) {
        if (!set.has((d + 1) % 7)) return (d + 1) % 7;
    }
    return 6;
}

/** Start of the running week that contains <paramref name="date"/>, given the weekday weeks start on. */
export function startOfWeek(date: Date, startDow: number): Date {
    const d = new Date(date.getFullYear(), date.getMonth(), date.getDate());
    d.setDate(d.getDate() - ((d.getDay() - startDow + 7) % 7));
    return d;
}

/** Shared by every report and list with a "Weekly" filter, so they all agree with the Time Clock settings. */
@Injectable({ providedIn: 'root' })
export class WeekStartService {
    private http = inject(HttpClient);
    private offDays = signal<number[] | null>(null);

    /** Weekday number weeks start on (updates once the settings arrive). */
    startDay = computed(() => weekStartDow(this.offDays()));

    /** Weekday numbers that are weekly off days (for greying them out). */
    offDayList = computed(() => this.offDays() ?? [5]);

    constructor() {
        this.http.get<{ success: boolean; data: { offDay?: number[] | null } }>(`${API_BASE}/timeclock/settings`).subscribe({
            next: (res) => this.offDays.set(res?.success ? (res.data?.offDay ?? null) : null),
            error: () => this.offDays.set(null)
        });
    }

    weekStart(date: Date): Date {
        return startOfWeek(date, this.startDay());
    }
}
