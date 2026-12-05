/**
 * Holidays (and similar date-only values) are stored as Unix ms representing UTC midnight
 * of the intended calendar day — never a real instant tied to any office/user timezone.
 * These helpers keep that convention consistent on both ends so the same calendar date is
 * preserved no matter what timezone the browser creating/reading it happens to be in.
 */

/** Local Date/date-picker selection -> Unix ms for UTC midnight of that same calendar day. */
export function localDateToUtcMs(date: Date): number {
    return Date.UTC(date.getFullYear(), date.getMonth(), date.getDate());
}

/** Unix ms (UTC midnight of a calendar day) -> local-midnight Date for display/date-pickers. */
export function utcMsToLocalDate(ms: number): Date {
    const d = new Date(ms);
    return new Date(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate());
}

/** Unix ms (UTC midnight of a calendar day) -> "year-month-day" key matching a local y/m/d key. */
export function utcMsToDateKey(ms: number): string {
    const d = new Date(ms);
    return `${d.getUTCFullYear()}-${d.getUTCMonth()}-${d.getUTCDate()}`;
}
