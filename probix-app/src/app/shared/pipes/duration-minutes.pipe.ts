import { Pipe, PipeTransform } from '@angular/core';

/** Formats a number of minutes as "45m" / "2h 15m"; "-" when there is no value. */
@Pipe({
    name: 'durationMinutes',
    standalone: true
})
export class DurationMinutesPipe implements PipeTransform {
    transform(minutes: number | null | undefined): string {
        if (minutes == null || isNaN(minutes)) return '-';
        const total = Math.round(minutes);
        const h = Math.floor(total / 60);
        const m = total % 60;
        if (h === 0) return `${m}m`;
        return m === 0 ? `${h}h` : `${h}h ${m}m`;
    }
}
