export enum ClientTypeEnum {
    Individual = 1,
    Group = 2
}

export const PriceMatchOptions = [
    { label: '80%', value: '80' },
    { label: '85%', value: '85' },
    { label: '90%', value: '90' },
    { label: '95%', value: '95' },
    { label: '100%', value: '100' }
];

export const ClientTypeOptions = [
    { label: 'Individual', value: ClientTypeEnum.Individual },
    { label: 'Group', value: ClientTypeEnum.Group }
];

export interface LeadRequest {
    client_type?: number | null;
    source_id: number;
    affiliate_name?: string | null;
    affiliate_phone?: string | null;
    comment?: string | null;

    client_information: ClientInformationRequest;
    client_requirement: ClientRequirementRequest;
}

export interface LeadAssignRequest {
    leadIds: number[];
    assign_to?: number;
    remarks?: string;
}

export interface LeadUpdateRequest extends LeadRequest {
    id: number;
    /** KYC only: the follow-up the seller plans for the next step. */
    next_follow_up_type?: number | null;
    next_follow_up_date?: number | null;
    next_follow_up_remarks?: string | null;
}

/* =======================
   CLIENT INFORMATION
======================= */

export interface ClientInformationRequest {
    full_name: string;
    address?: string | null;
    office_address?: string | null;
    gender?: string | null;
    occupation?: string | null;
    company_name?: string | null;
    designation?: string | null;
    email?: string | null;
    phone: string;
    alternative_phone?: string | null;
    overseas_country?: string | null;
    date_of_birth?: number | null; // epoch millis
}

/* =======================
   CLIENT REQUIREMENT
======================= */

export interface ClientRequirementRequest {
    purpose: number;
    product_type: number;
    property_type_id: number;
    city_id: number;
    area_id: number;
    zone?: string | null;
    min_size?: string | null;
    max_size?: string | null;
    measurement_unit_id?: number | null;
    facing?: string | null;
    min_budget?: string | null;
    max_budget?: string | null;
    bed_room?: string | null;
    bath_room?: string | null;
    balcony?: string | null;
    parking?: string | null;
    servant_room?: boolean | null;
    servant_bath?: boolean | null;
    titas_gas?: boolean | null;
    construction_status?: number | null;
    is_bachelor?: string | null;
    family_member?: string | null;
    time_of_rent?: number | null;
}

export interface LeadSource {
    id: number;
    name: string;
    serialNo: number;
}

export enum LeadActivityStatus {
    All = 0,
    LeadEntry = 1,
    Transfer = 2,
    Assign = 3,
    KYC = 4,
    Prospect = 5,
    HighProspect = 6,
    Token = 7,
    Registration = 8,
    Hold = 9,
    Junk = 10
}

export const LeadSteps = [
    { value: 0, label: 'All', icon: 'pi pi-list', tooltip: '', color: '#cae9ff' },
    { value: 1, label: 'Lead Entry', icon: 'pi pi-list', tooltip: 'Lead Entry', color: '#1d242c', disable: true },
    { value: 2, label: 'Transfer', icon: 'pi pi-right-left', tooltip: 'Transfer', color: '#f72585', disable: true },
    { value: 3, label: 'New Lead', icon: 'pi pi-check', tooltip: 'New Lead', color: '#4895ef' },
    { value: 4, label: 'KYC', icon: 'pi pi-sparkles', tooltip: 'KYC', color: '#43aa8b' },
    { value: 5, label: 'Prospect', icon: 'pi pi-wallet', tooltip: 'Prospect', color: '#3f37c9' },
    { value: 6, label: 'High Prospect', icon: 'pi pi-camera', tooltip: 'High Prospect', color: '#ffccd5' },
    { value: 7, label: 'Token', icon: 'pi pi-file-plus', tooltip: 'Token', color: '#4cc9f0' },
    { value: 8, label: 'Registration', icon: 'pi pi-book', tooltip: 'Registration', color: '#34a0a4' }
];

export interface Lead {
    id: number;
    clientId: number;
    clientRequirementId: number;

    clientType: number;
    sourceId: number;

    affiliateName?: string | null;
    affiliatePhone?: string | null;
    comment?: string | null;

    clientInformation: ClientInformation;
    clientRequirement: ClientRequirement;
    latestLeadActivity: LeadActivity;
    leadAssign?: LeadActivity | null;
    /** Follow-up deadline of the current assignment (Unix ms). */
    followUpDueAt?: number | null;
    /** LeadSlaStatus of the current assignment. */
    followUpSlaStatus?: number | null;
    /** Date of the oldest scheduled follow-up that is still open although its time has passed. */
    overdueFollowUpAt?: number | null;
    /** 0 none, 1 the first follow-up after assignment was missed, 2 a scheduled follow-up is overdue, 3 both. */
    missedKind?: number;
    /** The signed-in sales advisor may only look at this lead. */
    isReadOnly?: boolean;
    /** missed = first follow-up missed, waiting to be reassigned; transferred = now belongs to someone else;
     *  junk_requested = the seller asked to junk it and the call center has to decide. */
    readOnlyReason?: LeadReadOnlyReason;
    /** A junk request for this lead is waiting for the call center. */
    junkRequested?: boolean;
    /** Assigned and still in the pipeline, but no follow-up is planned. */
    noFollowUp?: boolean;
    leadActivities: LeadActivity[];

    createdBy: number;
    updatedBy?: number | null;
    createdAt: number;
    updatedAt?: number | null;
}

export interface ClientInformation {
    id: number;
    fullName: string;
    phone: string;

    address?: string | null;
    officeAddress?: string | null;
    gender?: string | null;
    occupation?: string | null;
    companyName?: string;
    designation?: string;

    govtId?: string | null;
    passportNo?: string | null;
    email?: string | null;
    alternativePhone?: string | null;
    overseasCountry?: string | null;
    dateOfbirth?: number | null;
}

export interface ClientRequirement {
    id: number;

    purpose: number;
    productType: number;
    propertyTypeId: number;
    propertyCategory: number;
    propertyTypeName: string;
    cityId: number;
    cityName: string;
    areaId: number;
    areaName: string;
    zone?: string | null;
    minSize?: string | null;
    maxSize?: string | null;

    measurementUnitId?: number | null;
    facing?: string | null;

    minBudget?: string | null;
    maxBudget?: string | null;

    bedRoom?: string | null;
    bathRoom?: string | null;
    balcony?: string | null;
    parking?: string | null;

    servantRoom?: boolean;
    servantBath?: boolean;
    titasGas?: boolean;

    constructionStatus?: number;
    isBachelor?: boolean | null;
    familyMember?: number | null;
    timeOfRent?: string | null;
}

export interface LeadActivity {
    id: number;
    leadId: number;

    status: number;
    /** Seller the lead was given to (assign / transfer activities). */
    assignTo?: number | null;
    activityAt?: number | null;

    priceMatch?: boolean | null;
    offeredPrice?: string | null;
    productIds?: number[] | null;
    tokenAmount?: string | null;
    remarks?: string | null;

    createdBy: number;
    updatedBy?: number | null;
    createdAt: number;
    updatedAt?: number | null;
}

export enum LeadOverviewTab {
    ActivitiesSchedule = 'Activities & Schedule',
    LeadInfo = 'Lead Info'
}

export interface LeadSchedule {
    lead_id: number;
    follow_up_type: number;
    follow_up_date: number;
    remarks?: string;
}

export interface LeadScheduleComplete {
    id: number;
    completed_note: string;
    url?: string;
}

export interface LeadProgressRequest {
    lead_id: number;
    status: LeadActivityStatus;

    activity_at?: number | null;
    price_match?: number | null;
    offered_price?: number | null;

    productIds?: number[] | null;

    token_amount?: number | null;
    /** Registration step only. */
    registration_amount?: number | null;
    commission_amount?: number | null;
    remarks?: string | null;

    /** Required for KYC / Prospect / High Prospect / Token; not used for Registration and Junk. */
    next_follow_up_type?: number | null;
    next_follow_up_date?: number | null;
    next_follow_up_remarks?: string | null;
}

/** How many leads each state of the lead list holds. */
export interface LeadStateCounts {
    new: number;
    assigned: number;
    missed: number;
    all: number;
}

export type LeadReadOnlyReason = 'missed' | 'transferred' | 'junk_requested' | null;

// ── Junk requests: sellers ask, the call center approves the junk or reassigns the lead ──

export enum LeadJunkRequestStatus {
    Pending = 0,
    Approved = 1,
    Reassigned = 2
}

export interface LeadJunkRequestCreate {
    lead_id: number;
    reason: string;
    /** The follow-up the seller was working on; it is completed with completed_note. */
    follow_up_id?: number | null;
    completed_note?: string | null;
}

export interface LeadJunkRequestDecision {
    /** What the client said on the review call (required). */
    note: string;
    assign_to?: number;
    remarks?: string | null;
}

export interface LeadJunkRequestItem {
    id: number;
    leadId: number;
    status: LeadJunkRequestStatus;
    reason: string;
    requestedAt: number;
    requestedBy: number;
    requestedByName?: string | null;
    reviewerId: number;
    reviewerName?: string | null;
    decidedBy?: number | null;
    decidedByName?: string | null;
    decidedAt?: number | null;
    decisionNote?: string | null;
    reassignedTo?: number | null;
    reassignedToName?: string | null;
    clientName?: string | null;
    clientPhone?: string | null;
    purpose?: number | null;
    areaName?: string | null;
    followUpId?: number | null;
    followUpDate?: number | null;
    followUpDone: boolean;
    /** Last real step (KYC, Prospect…) as a LeadActivityStatus value. */
    lastStep?: number | null;
}

export interface LeadJunkRequestList {
    success: boolean;
    data: LeadJunkRequestItem[];
    pendingCount: number;
    scope: 'mine' | 'all' | 'requested';
    canSeeAll: boolean;
    message?: string;
}
