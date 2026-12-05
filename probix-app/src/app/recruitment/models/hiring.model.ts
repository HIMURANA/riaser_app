export type HiringStepType = 'Test' | 'Interview' | 'Final' | 'Other';
export type CandidateStepStatus = 'Pending' | 'Scheduled' | 'Passed' | 'Failed' | 'Skipped';
export type MessageChannel = 'Email' | 'WhatsApp' | 'Call';
export type MessageStatus = 'Sent' | 'Failed' | 'Logged';

export interface HiringStep {
    id: number;
    job_circular_id: number;
    name: string;
    step_type: HiringStepType;
    sort_order: number;
    pass_mark: number | null;
    condition_note: string | null;
    /** Candidates who already have progress on this step (such a step can't be deleted). */
    candidate_count: number;
}

export interface HiringStepRequest {
    id?: number;
    job_circular_id: number;
    name: string;
    step_type: HiringStepType;
    pass_mark: number | null;
    condition_note: string | null;
}

export interface CandidateStep {
    id: number;
    candidate_id: number;
    hiring_step_id: number;
    step_name: string;
    step_type: HiringStepType;
    sort_order: number;
    pass_mark: number | null;
    condition_note: string | null;
    status: CandidateStepStatus;
    /** Unix ms (a real instant). */
    scheduled_at: number | null;
    venue: string | null;
    interviewer: string | null;
    score: number | null;
    remark: string | null;
    decided_at: number | null;
}

export interface BoardStep {
    id: number;
    name: string;
    step_type: HiringStepType;
    sort_order: number;
    pass_mark: number | null;
}

export interface BoardCandidate {
    id: number;
    name: string;
    phone: string | null;
    email: string | null;
    status: string;
    current_position: string | null;
    experience_years: number | null;
    /** 'not_started' | a hiring step id | 'completed' */
    column: string;
    steps_total: number;
    steps_done: number;
    current_step_status: CandidateStepStatus | null;
    scheduled_at: number | null;
}

export interface Board {
    steps: BoardStep[];
    candidates: BoardCandidate[];
    rejected_count: number;
}

export interface ScheduleItem {
    candidate_step_id: number;
    candidate_id: number;
    candidate_name: string;
    candidate_phone: string | null;
    job_circular_code: string | null;
    job_circular_title: string | null;
    step_name: string;
    step_type: HiringStepType;
    scheduled_at: number;
    venue: string | null;
    interviewer: string | null;
}

export interface CandidateMessage {
    id: number;
    channel: MessageChannel;
    status: MessageStatus;
    to_address: string | null;
    subject: string | null;
    body: string | null;
    error: string | null;
    candidate_step_id: number | null;
    created_at: number;
    sent_by: string | null;
}

export interface SendMessageRequest {
    channel: MessageChannel;
    candidate_step_id: number | null;
    subject: string | null;
    body: string;
    send: boolean;
    whatsapp_template?: string | null;
    variables?: Record<string, string> | null;
}

export const STEP_TYPE_OPTIONS: { label: string; value: HiringStepType; icon: string }[] = [
    { label: 'Online / written test', value: 'Test', icon: 'pi pi-desktop' },
    { label: 'Interview', value: 'Interview', icon: 'pi pi-comments' },
    { label: 'Final interview (MD / CEO)', value: 'Final', icon: 'pi pi-star' },
    { label: 'Other', value: 'Other', icon: 'pi pi-flag' }
];

/** One-click starting point for a new circular; fully editable afterwards. */
export const SUGGESTED_STEPS: Omit<HiringStepRequest, 'job_circular_id'>[] = [
    { name: 'Online test', step_type: 'Test', pass_mark: 60, condition_note: 'Minimum 60% to move forward.' },
    { name: 'Technical interview', step_type: 'Interview', pass_mark: null, condition_note: null },
    { name: 'Interview with MD / CEO', step_type: 'Final', pass_mark: null, condition_note: null }
];

export function stepTypeIcon(type: HiringStepType): string {
    return STEP_TYPE_OPTIONS.find((o) => o.value === type)?.icon ?? 'pi pi-flag';
}

export function stepStatusSeverity(status: CandidateStepStatus): 'info' | 'warn' | 'success' | 'danger' | 'secondary' {
    switch (status) {
        case 'Passed':
            return 'success';
        case 'Failed':
            return 'danger';
        case 'Scheduled':
            return 'info';
        case 'Skipped':
            return 'secondary';
        default:
            return 'warn';
    }
}

export function messageStatusSeverity(status: MessageStatus): 'success' | 'danger' | 'secondary' {
    return status === 'Sent' ? 'success' : status === 'Failed' ? 'danger' : 'secondary';
}

// ── Message templates ────────────────────────────────────────────────────────

export interface TemplateContext {
    candidate_name: string;
    job_title: string;
    step_name?: string;
    date?: string;
    time?: string;
    venue?: string;
    sender_name?: string;
}

export interface MessageTemplate {
    id: string;
    label: string;
    subject: string;
    body: string;
}

export const MESSAGE_TEMPLATES: MessageTemplate[] = [
    {
        id: 'invite',
        label: 'Interview / test invitation',
        subject: '{{step_name}} for {{job_title}}',
        body: 'Dear {{candidate_name}},\n\nThank you for applying for the position of {{job_title}}. We would like to invite you to the next stage: {{step_name}}.\n\nDate: {{date}}\nTime: {{time}}\nVenue / link: {{venue}}\n\nPlease reply to confirm your availability.\n\nBest regards,\n{{sender_name}}'
    },
    {
        id: 'reminder',
        label: 'Reminder',
        subject: 'Reminder: {{step_name}} on {{date}}',
        body: 'Dear {{candidate_name}},\n\nThis is a reminder about your {{step_name}} for {{job_title}} on {{date}} at {{time}}.\nVenue / link: {{venue}}\n\nBest regards,\n{{sender_name}}'
    },
    {
        id: 'shortlist',
        label: 'Shortlisted / moving forward',
        subject: 'Update on your application for {{job_title}}',
        body: 'Dear {{candidate_name}},\n\nThank you for your time. We are pleased to let you know you are moving forward in the hiring process for {{job_title}}. We will contact you shortly with the next steps.\n\nBest regards,\n{{sender_name}}'
    },
    {
        id: 'reject',
        label: 'Regret / not selected',
        subject: 'Your application for {{job_title}}',
        body: 'Dear {{candidate_name}},\n\nThank you for your interest in {{job_title}} and for the time you invested in our process. After careful consideration we will not be moving forward with your application at this time. We wish you every success.\n\nBest regards,\n{{sender_name}}'
    },
    {
        id: 'custom',
        label: 'Blank message',
        subject: '',
        body: ''
    }
];

export function fillTemplate(text: string, ctx: TemplateContext): string {
    const values: Record<string, string> = {
        candidate_name: ctx.candidate_name,
        job_title: ctx.job_title,
        step_name: ctx.step_name ?? 'the next step',
        date: ctx.date ?? '[date]',
        time: ctx.time ?? '[time]',
        venue: ctx.venue ?? '[venue]',
        sender_name: ctx.sender_name ?? 'HR Team'
    };
    return text.replace(/{{\s*(\w+)\s*}}/g, (_, key: string) => values[key] ?? '');
}

// ── WhatsApp Cloud API templates ─────────────────────────────────────────────

export type WhatsAppTemplateStatus = 'APPROVED' | 'PENDING' | 'REJECTED' | 'PAUSED' | 'NOT_SUBMITTED' | string;

export interface WhatsAppTemplate {
    name: string;
    label: string;
    language: string;
    /** Named variables in the order Meta expects them ({{1}}, {{2}}…). */
    variables: string[];
    /** Body with named placeholders, e.g. "Hello {{candidate_name}}, …". */
    body: string;
    /** Null when Meta can't be asked (business account id not configured). */
    status: WhatsAppTemplateStatus | null;
    reason: string | null;
}

export interface WhatsAppTemplateInfo {
    can_send: boolean;
    can_manage: boolean;
    templates: WhatsAppTemplate[];
}

export interface TemplateSubmitResult {
    name: string;
    ok: boolean;
    message: string;
}

/** Variables the server always fills from the candidate, so the user never types them. */
export const AUTO_TEMPLATE_VARIABLES = ['candidate_name', 'job_title'];

export function renderWhatsAppBody(template: WhatsAppTemplate, values: Record<string, string>): string {
    return template.body.replace(/{{\s*(\w+)\s*}}/g, (_, key: string) => values[key] || `[${key.replace(/_/g, ' ')}]`);
}

/** The text exactly as Meta stores it (positional placeholders), for creating a template by hand. */
export function numberedBody(template: WhatsAppTemplate): string {
    let text = template.body;
    template.variables.forEach((v, i) => (text = text.split(`{{${v}}}`).join(`{{${i + 1}}}`)));
    return text;
}

export function templateStatusSeverity(status: WhatsAppTemplateStatus | null): 'success' | 'warn' | 'danger' | 'secondary' {
    switch (status) {
        case 'APPROVED':
            return 'success';
        case 'PENDING':
            return 'warn';
        case 'REJECTED':
        case 'PAUSED':
            return 'danger';
        default:
            return 'secondary';
    }
}
