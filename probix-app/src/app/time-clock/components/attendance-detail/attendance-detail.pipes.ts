import { Pipe, PipeTransform } from '@angular/core';
import { MonthSummary } from './attendance-detail';

/** Sums a numeric field across all 12 MonthSummary objects */
@Pipe({ name: 'yearTotal', standalone: true, pure: true })
export class YearTotalPipe implements PipeTransform {
    transform(summaries: MonthSummary[], field: 'present' | 'late' | 'earlyIn' | 'earlyExit' | 'lateExit' | 'absent' | 'leave'): number {
        return summaries.reduce((acc, s) => acc + s[field], 0);
    }
}

/** Sums total minutes across all 12 MonthSummary objects */
@Pipe({ name: 'yearTotalMin', standalone: true, pure: true })
export class YearTotalMinPipe implements PipeTransform {
    transform(summaries: MonthSummary[]): number {
        return summaries.reduce((acc, s) => acc + s.totalMinutes, 0);
    }
}
