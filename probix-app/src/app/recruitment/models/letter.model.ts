export type LetterType = 'Offer' | 'Appointment';
export type LetterStatus = 'Draft' | 'Sent' | 'Accepted' | 'Declined' | 'Withdrawn';

export interface Letter {
    id: number;
    candidate_id: number;
    candidate_name: string;
    candidate_email: string | null;
    candidate_phone: string | null;
    job_circular_code: string | null;
    type: LetterType;
    reference_no: string;
    designation: string;
    department: string | null;
    salary: number;
    /** Date-only, Unix ms at UTC midnight. */
    joining_date: number | null;
    valid_until: number | null;
    body: string;
    signatory_name: string | null;
    signatory_title: string | null;
    status: LetterStatus;
    sent_at: number | null;
    responded_at: number | null;
    response_note: string | null;
    created_at: number;
}

export interface LetterRequest {
    id?: number;
    candidate_id: number;
    type: LetterType;
    designation: string;
    department: string | null;
    salary: number;
    joining_date: number | null;
    valid_until: number | null;
    body: string | null;
    signatory_name: string | null;
    signatory_title: string | null;
}

export interface ReadyCandidate {
    id: number;
    name: string;
    email: string | null;
    phone: string | null;
    job_circular_id: number | null;
    job_circular_code: string | null;
    job_circular_title: string | null;
    department: string | null;
    expected_salary: number | null;
    current_position: string | null;
    experience_years: number | null;
}

export interface SendResult {
    channel: 'Email' | 'WhatsApp';
    ok: boolean;
    message: string;
}

export const LETTER_TYPE_LABEL: Record<LetterType, string> = {
    Offer: 'Offer letter',
    Appointment: 'Appointment letter'
};

export const LETTER_STATUS_OPTIONS: { label: string; value: LetterStatus | 'All' }[] = [
    { label: 'All', value: 'All' },
    { label: 'Draft', value: 'Draft' },
    { label: 'Sent', value: 'Sent' },
    { label: 'Accepted', value: 'Accepted' },
    { label: 'Declined', value: 'Declined' },
    { label: 'Withdrawn', value: 'Withdrawn' }
];

export function letterStatusSeverity(status: LetterStatus): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status) {
        case 'Accepted':
            return 'success';
        case 'Sent':
            return 'info';
        case 'Draft':
            return 'warn';
        case 'Declined':
            return 'danger';
        default:
            return 'secondary';
    }
}

/** An offer/appointment that still counts (not declined or withdrawn). */
export function isActiveLetter(letter: Letter): boolean {
    return letter.status === 'Draft' || letter.status === 'Sent' || letter.status === 'Accepted';
}

export function formatSalary(amount: number): string {
    return `BDT ${amount.toLocaleString('en-US')}`;
}
