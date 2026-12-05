export type EmploymentType = 'FullTime' | 'PartTime' | 'Contract' | 'Internship' | 'Remote';
export type JobCircularStatus = 'Draft' | 'Published' | 'Closed';

export interface JobCircular {
    id: number;
    code: string;
    title: string;
    slug: string;
    department_id: number | null;
    department_name: string | null;
    branch_id: number | null;
    branch_name: string | null;
    location: string | null;
    employment_type: EmploymentType;
    vacancy: number;
    experience_min: number | null;
    experience_max: number | null;
    salary_min: number | null;
    salary_max: number | null;
    is_salary_negotiable: boolean;
    education: string | null;
    skills: string | null;
    description: string | null;
    responsibilities: string | null;
    requirements: string | null;
    benefits: string | null;
    /** Unix ms, UTC midnight of the deadline day (see calendar-date.util). */
    deadline: number | null;
    status: JobCircularStatus;
    published_at: number | null;
    candidate_count: number;
    created_at: number;
    updated_at: number | null;
}

export interface JobCircularRequest {
    id?: number;
    title: string;
    department_id: number | null;
    branch_id: number | null;
    location: string | null;
    employment_type: EmploymentType;
    vacancy: number;
    experience_min: number | null;
    experience_max: number | null;
    salary_min: number | null;
    salary_max: number | null;
    is_salary_negotiable: boolean;
    education: string | null;
    skills: string | null;
    description: string | null;
    responsibilities: string | null;
    requirements: string | null;
    benefits: string | null;
    deadline: number | null;
}

export const EMPLOYMENT_TYPE_OPTIONS: { label: string; value: EmploymentType }[] = [
    { label: 'Full time', value: 'FullTime' },
    { label: 'Part time', value: 'PartTime' },
    { label: 'Contract', value: 'Contract' },
    { label: 'Internship', value: 'Internship' },
    { label: 'Remote', value: 'Remote' }
];

export const STATUS_OPTIONS: { label: string; value: JobCircularStatus }[] = [
    { label: 'Draft', value: 'Draft' },
    { label: 'Published', value: 'Published' },
    { label: 'Closed', value: 'Closed' }
];

export function employmentTypeLabel(type: EmploymentType): string {
    return EMPLOYMENT_TYPE_OPTIONS.find((o) => o.value === type)?.label ?? type;
}

export function statusSeverity(status: JobCircularStatus): 'success' | 'warn' | 'secondary' {
    switch (status) {
        case 'Published':
            return 'success';
        case 'Draft':
            return 'warn';
        default:
            return 'secondary';
    }
}

export function skillList(skills: string | null | undefined): string[] {
    return (skills ?? '')
        .split(',')
        .map((s) => s.trim())
        .filter((s) => s.length > 0);
}

export function salaryText(c: Pick<JobCircular, 'salary_min' | 'salary_max' | 'is_salary_negotiable'>): string {
    const fmt = (n: number) => `৳${n.toLocaleString('en-US')}`;
    let range = '';
    if (c.salary_min != null && c.salary_max != null) range = `${fmt(c.salary_min)} – ${fmt(c.salary_max)}`;
    else if (c.salary_min != null) range = `From ${fmt(c.salary_min)}`;
    else if (c.salary_max != null) range = `Up to ${fmt(c.salary_max)}`;

    if (range && c.is_salary_negotiable) return `${range} (negotiable)`;
    if (range) return range;
    return c.is_salary_negotiable ? 'Negotiable' : 'Not disclosed';
}

export function experienceText(c: Pick<JobCircular, 'experience_min' | 'experience_max'>): string {
    const { experience_min: min, experience_max: max } = c;
    if (min != null && max != null) return min === max ? `${min} yr` : `${min}–${max} yrs`;
    if (min != null) return `${min}+ yrs`;
    if (max != null) return `Up to ${max} yrs`;
    return 'Not specified';
}

const DAY_MS = 86_400_000;

/** Deadline day is inclusive: it stays open through the whole of that day. */
export function deadlineInfo(deadline: number | null, status: JobCircularStatus): { text: string; tone: 'ok' | 'soon' | 'expired' | 'none' } {
    if (deadline == null) return { text: 'No deadline', tone: 'none' };
    const daysLeft = Math.ceil((deadline + DAY_MS - Date.now()) / DAY_MS);
    if (daysLeft <= 0) return { text: 'Deadline passed', tone: status === 'Closed' ? 'none' : 'expired' };
    if (daysLeft === 1) return { text: 'Last day', tone: 'soon' };
    if (daysLeft <= 3) return { text: `${daysLeft} days left`, tone: 'soon' };
    return { text: `${daysLeft} days left`, tone: 'ok' };
}
