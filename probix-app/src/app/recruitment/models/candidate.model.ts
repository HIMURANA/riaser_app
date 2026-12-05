export type CandidateSource = 'Manual' | 'Website' | 'Email';
export type CandidateStatus = 'Applied' | 'InProcess' | 'Rejected' | 'Offered' | 'Joined';
export type AiParseStatus = 'NotRun' | 'Parsed' | 'Failed';

export interface Candidate {
    id: number;
    job_circular_id: number | null;
    job_circular_code: string | null;
    job_circular_title: string | null;
    name: string;
    email: string | null;
    phone: string | null;
    source: CandidateSource;
    has_cv: boolean;
    cv_original_name: string | null;
    current_company: string | null;
    current_position: string | null;
    experience_years: number | null;
    current_salary: number | null;
    expected_salary: number | null;
    education: string | null;
    skills: string | null;
    address: string | null;
    summary: string | null;
    cover_letter: string | null;
    notes: string | null;
    status: CandidateStatus;
    ai_status: AiParseStatus;
    /** Probix user created when the candidate joined. */
    user_id: number | null;
    /** Unix ms */
    created_at: number;
    updated_at: number | null;
}

export interface CandidateRequest {
    id?: number;
    job_circular_id: number | null;
    name: string;
    email: string | null;
    phone: string | null;
    current_company: string | null;
    current_position: string | null;
    experience_years: number | null;
    current_salary: number | null;
    expected_salary: number | null;
    education: string | null;
    skills: string | null;
    address: string | null;
    summary: string | null;
    cover_letter: string | null;
    notes: string | null;
    /** Create only: stored name returned by the CV extract step. */
    cv_file?: string | null;
    cv_original_name?: string | null;
    ai_status?: AiParseStatus | null;
}

export interface CvExtractResult {
    cv_file: string;
    cv_original_name: string;
    ai_status: AiParseStatus;
    ai_message: string | null;
    extracted: {
        name: string | null;
        email: string | null;
        phone: string | null;
        current_company: string | null;
        current_position: string | null;
        experience_years: number | null;
        current_salary: number | null;
        expected_salary: number | null;
        education: string | null;
        skills: string | null;
        address: string | null;
        summary: string | null;
    } | null;
}

export const CANDIDATE_STATUS_OPTIONS: { label: string; value: CandidateStatus }[] = [
    { label: 'Applied', value: 'Applied' },
    { label: 'In process', value: 'InProcess' },
    { label: 'Offered', value: 'Offered' },
    { label: 'Joined', value: 'Joined' },
    { label: 'Rejected', value: 'Rejected' }
];

export const CANDIDATE_SOURCE_LABEL: Record<CandidateSource, string> = {
    Manual: 'Added manually',
    Website: 'Website',
    Email: 'Email'
};

export function candidateStatusLabel(status: CandidateStatus): string {
    return CANDIDATE_STATUS_OPTIONS.find((o) => o.value === status)?.label ?? status;
}

export function candidateStatusSeverity(status: CandidateStatus): 'info' | 'warn' | 'success' | 'danger' | 'secondary' {
    switch (status) {
        case 'Applied':
            return 'info';
        case 'InProcess':
            return 'warn';
        case 'Offered':
            return 'secondary';
        case 'Joined':
            return 'success';
        case 'Rejected':
            return 'danger';
    }
}

export function initials(name: string): string {
    const parts = name.trim().split(/\s+/).filter(Boolean);
    return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase() || '?';
}

/** Wire `wa.me` needs a country-coded number; local Bangladeshi numbers start with 0. */
export function whatsappLink(phone: string | null): string | null {
    if (!phone) return null;
    const digits = phone.replace(/\D/g, '');
    if (digits.length < 7) return null;
    const msisdn = digits.startsWith('880') ? digits : digits.startsWith('0') ? '88' + digits : digits.length === 10 ? '880' + digits : digits;
    return `https://wa.me/${msisdn}`;
}
