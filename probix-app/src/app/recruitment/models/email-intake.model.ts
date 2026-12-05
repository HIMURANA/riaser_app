export type IntakeOutcome = 'Imported' | 'Duplicate' | 'Skipped' | 'Failed';

export interface IntakeLogItem {
    id: number;
    from_email: string | null;
    subject: string | null;
    outcome: IntakeOutcome;
    detail: string | null;
    candidate_id: number | null;
    /** Who the email became (set for imported and duplicate applications). */
    candidate_name: string | null;
    job_circular_code: string | null;
    job_circular_title: string | null;
    /** True when this email was handled by the most recent mailbox check. */
    in_last_check: boolean;
    /** Unix ms */
    created_at: number;
}

export interface IntakeStatus {
    enabled: boolean;
    configured: boolean;
    is_running: boolean;
    mailbox: string | null;
    last_run_at: number | null;
    last_success_at: number | null;
    last_error: string | null;
    /** How many days back each check reads. */
    lookback_days: number;
    /** scanned = all emails found; examined = those quoting a job code. */
    last_run: { scanned: number; examined: number; imported: number; duplicates: number; failed: number } | null;
    recent: IntakeLogItem[];
}

export function outcomeSeverity(outcome: IntakeOutcome): 'success' | 'info' | 'secondary' | 'danger' {
    switch (outcome) {
        case 'Imported':
            return 'success';
        case 'Duplicate':
            return 'info';
        case 'Failed':
            return 'danger';
        default:
            return 'secondary';
    }
}
