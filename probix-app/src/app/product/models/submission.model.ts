/** Public property submissions (from the website) — mirrors api/property-submissions (snake_case). */

export type SubmissionStatus = 'New' | 'Contacted' | 'InformationCollection' | 'Qualified' | 'Converted' | 'Rejected' | 'Duplicate';
export type SubmissionLevel = 'ContactOnly' | 'MinimalInfo' | 'Partial' | 'NearComplete' | 'Complete';
export type SubmissionHistoryType = 'Created' | 'Assigned' | 'StatusChanged' | 'Contacted' | 'Note' | 'Updated' | 'DuplicateFlagged' | 'ImageAdded' | 'Converted' | 'Rejected' | 'SentToOnboarding';
type Severity = 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';

export interface PropertySubmission {
    id: number;
    code: string;
    /** Website | Manual | MetaAd */
    source: string;
    ad_campaign_id: number | null;
    ad_campaign: string | null;
    status: SubmissionStatus;
    level: SubmissionLevel;
    completion_score: number;
    name: string;
    phone: string;
    whatsapp: string | null;
    email: string | null;
    preferred_contact: string | null;
    purpose: string | null;
    property_type_id: number | null;
    property_type: string | null;
    city_id: number | null;
    city: string | null;
    area_id: number | null;
    area: string | null;
    location_text: string | null;
    address: string | null;
    size: number | null;
    measurement_unit_id: number | null;
    size_unit: string | null;
    price: number | null;
    price_negotiable: boolean | null;
    bedrooms: number | null;
    bathrooms: number | null;
    balconies: number | null;
    floor: string | null;
    facing: string | null;
    condition: string | null;
    ownership_type: string | null;
    description: string | null;
    amenities: string[];
    ai_assisted: boolean;
    assigned_to: number | null;
    assigned_name: string | null;
    first_contact_at: number | null;
    last_contact_at: number | null;
    contact_count: number;
    is_overdue: boolean;
    onboarding_assignee_id: number | null;
    onboarding_assignee_name: string | null;
    onboarding_assigned_at: number | null;
    onboarding_note: string | null;
    priority: number;
    next_action_at: number | null;
    is_possible_duplicate: boolean;
    duplicate_reason: string | null;
    duplicate_of_id: number | null;
    duplicate_of_code: string | null;
    converted_product_id: number | null;
    rejected_reason: string | null;
    image_count: number;
    created_at: number;
    updated_at: number | null;
}

export interface SubmissionHistoryItem {
    id: number;
    type: SubmissionHistoryType;
    from_status: SubmissionStatus | null;
    to_status: SubmissionStatus | null;
    note: string | null;
    next_action_at: number | null;
    by: number;
    by_name: string | null;
    related_user: number | null;
    related_user_name: string | null;
    at: number;
}

export interface SubmissionDetail {
    submission: PropertySubmission;
    converted_property_id: string | null;
    images: { id: number; name: string | null; size: number }[];
    history: SubmissionHistoryItem[];
}

export interface SubmissionListQuery {
    search?: string;
    status?: SubmissionStatus | null;
    level?: SubmissionLevel | null;
    assigned_to?: number | null;
    unassigned?: boolean;
    duplicates?: boolean;
    from?: number | null;
    to?: number | null;
    sort?: string;
    dir?: 'asc' | 'desc';
    page: number;
    page_size: number;
}

export interface SubmissionListResult {
    items: PropertySubmission[];
    total: number;
    page: number;
    page_size: number;
    status_counts: Partial<Record<SubmissionStatus, number>>;
}

export const SUBMISSION_STATUSES: { value: SubmissionStatus; label: string }[] = [
    { value: 'New', label: 'New' },
    { value: 'Contacted', label: 'Contacted' },
    { value: 'InformationCollection', label: 'Collecting info' },
    { value: 'Qualified', label: 'Qualified' },
    { value: 'Converted', label: 'Converted' },
    { value: 'Rejected', label: 'Rejected' },
    { value: 'Duplicate', label: 'Duplicate' }
];

/** Statuses staff may set by hand (Converted/Rejected have their own actions). */
export const SETTABLE_STATUSES = SUBMISSION_STATUSES.filter((s) => s.value !== 'Converted' && s.value !== 'Rejected');

export const SUBMISSION_LEVELS: { value: SubmissionLevel; label: string }[] = [
    { value: 'ContactOnly', label: 'Contact only' },
    { value: 'MinimalInfo', label: 'Minimal info' },
    { value: 'Partial', label: 'Partial' },
    { value: 'NearComplete', label: 'Near complete' },
    { value: 'Complete', label: 'Complete' }
];

export const statusLabel = (s: SubmissionStatus) => SUBMISSION_STATUSES.find((x) => x.value === s)?.label ?? s;
export const levelLabel = (l: SubmissionLevel) => SUBMISSION_LEVELS.find((x) => x.value === l)?.label ?? l;

export const statusSeverity = (s: SubmissionStatus): Severity =>
    (({ New: 'info', Contacted: 'warn', InformationCollection: 'warn', Qualified: 'success', Converted: 'contrast', Rejected: 'danger', Duplicate: 'secondary' }) as Record<string, Severity>)[s] ?? 'secondary';

export const levelSeverity = (l: SubmissionLevel): Severity => (({ ContactOnly: 'secondary', MinimalInfo: 'warn', Partial: 'info', NearComplete: 'success', Complete: 'success' }) as Record<string, Severity>)[l] ?? 'secondary';

/** What staff should do next, derived from status + completeness (shown in the "Next action" column). */
export function nextAction(s: PropertySubmission): string {
    switch (s.status) {
        case 'New':
            return s.level === 'ContactOnly' ? 'Call the owner and collect details' : s.level === 'Complete' || s.level === 'NearComplete' ? 'Call to verify ownership & details' : 'Call to confirm and fill the gaps';
        case 'Contacted':
        case 'InformationCollection':
            return 'Collect missing information';
        case 'Qualified':
            return 'Convert to property (DC form)';
        case 'Converted':
            return 'Continue in Listing';
        case 'Rejected':
            return 'Closed';
        default:
            return 'Review duplicate';
    }
}

export const AMENITY_LABELS: Record<string, string> = {
    lift: 'Lift', service_lift: 'Service lift', lobby: 'Lobby', terrace: 'Terrace', planter: 'Planter', central_ac: 'Central AC', double_glazed: 'Double glazed windows', furnished: 'Furnished',
    intercom: 'Intercom', storage: 'Storage', community_space: 'Community space', prayer_room: 'Prayer room', helpdesk: '24h help desk', cctv: 'CCTV', guard: 'Guard', visitor_log: 'Visitor log',
    fire_alarm: 'Fire alarm', fire_exit: 'Fire exit', fire_extinguisher: 'Fire extinguisher', sprinkler: 'Sprinkler', fire_hose: 'Fire hose', generator: 'Generator', gas: 'Gas', maintenance: 'Maintenance staff',
    cleaning: 'Cleaning', laundry: 'Laundry', canteen: 'Canteen', car_parking: 'Car parking', gym: 'Gym', swimming_pool: 'Swimming pool', garden: 'Garden', sports: 'Sports area', steam_room: 'Steam room',
    jacuzzi: 'Jacuzzi', bbq: 'BBQ area', daycare: 'Day care', first_aid: 'First aid', atm: 'ATM', pet_friendly: 'Pet friendly', wheelchair_ramp: 'Wheelchair ramp', step_free_entry: 'Step-free entry'
};

/** Call-center queue (GET property-submissions/follow-ups). */
export type FollowUpView = 'open' | 'new' | 'today' | 'overdue' | 'scheduled' | 'qualified' | 'all';

export interface FollowUpCounts {
    new: number;
    today: number;
    overdue: number;
    scheduled: number;
    qualified: number;
    open: number;
}

export interface FollowUpResult {
    items: PropertySubmission[];
    total: number;
    page: number;
    page_size: number;
    counts: FollowUpCounts;
}

/** Product person's list (GET property-submissions/onboarding-tasks). */
export type OnboardingView = 'waiting' | 'done' | 'rejected';

export interface OnboardingTask {
    submission: PropertySubmission;
    sent_by: string | null;
}

export interface OnboardingResult {
    items: OnboardingTask[];
    total: number;
    page: number;
    page_size: number;
    counts: { waiting: number; done: number; rejected: number };
}

export interface PersonOption {
    id: number;
    name: string;
}

/** Where an owner submission came from, as one readable label ("Facebook ad: <campaign>", "Website"). */
export const sourceLabel = (s: Pick<PropertySubmission, 'source' | 'ad_campaign'>) => (s.source === 'MetaAd' ? 'Facebook ad' + (s.ad_campaign ? ': ' + s.ad_campaign : '') : s.source === 'Manual' ? 'Added by staff' : 'Website');
