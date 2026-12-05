export enum AdQueryStatus {
    Open = 1,
    Converted = 2,
    Junk = 3,
    Duplicate = 4,
    /** Moved to Owner Follow-up (the ad now collects owners). */
    Moved = 5
}

export enum AdQueryStage {
    Normal = 1,
    Prospect = 2,
    HighProspect = 3
}

export enum AdQueryActivityKind {
    Received = 1,
    Assigned = 2,
    Call = 3,
    Note = 4,
    Classified = 5,
    Converted = 6,
    Junk = 7,
    Reopened = 8,
    Scheduled = 9,
    Duplicate = 10
}

export interface AdQueryUserRef {
    id: number;
    name: string;
}

export interface AdQueryListItem {
    id: number;
    clientName: string;
    phone?: string | null;
    email?: string | null;
    receivedAt: number;
    status: AdQueryStatus;
    stage?: AdQueryStage | null;
    dueAt?: number | null;
    lastContactAt?: number | null;
    contactCount: number;
    leadId?: number | null;
    duplicateOfQueryId?: number | null;
    /** How many queries (this one included) came from the same phone; 0 when it is the only one. */
    sameClientCount?: number;
    /** A lead that already exists for this phone (not the one this query made). */
    clientLeadId?: number | null;
    adCampaignId?: number | null;
    campaign?: string | null;
    piCode?: string | null;
    /** 1 = Meta lead ad, 2 = enquiry from the public website. */
    source?: number;
    isOverdue: boolean;
    assignee?: AdQueryUserRef | null;
    salesPerson?: AdQueryUserRef | null;
}

export interface AdQueryCounts {
    open: number;
    overdue: number;
    converted: number;
    junk: number;
    duplicate: number;
    /** Open / closed queries that share a phone with another query or a lead and are not marked yet. */
    repeat: number;
}

export interface AdQueryRelatedItem {
    id: number;
    clientName: string;
    status: AdQueryStatus;
    receivedAt: number;
    leadId?: number | null;
    campaign?: string | null;
    source?: number;
    assignee?: AdQueryUserRef | null;
    canOpen: boolean;
}

/** Everything else the same client (same phone) has sent or become. */
export interface AdQueryRelated {
    leadId?: number | null;
    queries: AdQueryRelatedItem[];
}

export interface AdQueryPage {
    counts: AdQueryCounts;
    total: number;
    page: number;
    pageSize: number;
    items: AdQueryListItem[];
}

export interface AdQueryActivity {
    id: number;
    kind: AdQueryActivityKind;
    note?: string | null;
    nextFollowUpAt?: number | null;
    createdAt: number;
    by?: AdQueryUserRef | null;
    assignee?: AdQueryUserRef | null;
}

export interface AdQueryDetail extends AdQueryListItem {
    firstContactAt?: number | null;
    closedAt?: number | null;
    remarks?: string | null;
    metaFormId?: string | null;
    answers: { question: string; answer: string }[];
    activities: AdQueryActivity[];
}

export const AdQueryStageOptions = [
    { label: 'Normal lead', value: AdQueryStage.Normal, severity: 'secondary' as const, icon: 'pi pi-user' },
    { label: 'Prospect lead', value: AdQueryStage.Prospect, severity: 'info' as const, icon: 'pi pi-star' },
    { label: 'High prospect lead', value: AdQueryStage.HighProspect, severity: 'success' as const, icon: 'pi pi-bolt' }
];

export const AdQueryActivityLabels: Record<number, { label: string; icon: string }> = {
    [AdQueryActivityKind.Received]: { label: 'Received', icon: 'pi pi-inbox' },
    [AdQueryActivityKind.Assigned]: { label: 'Assigned', icon: 'pi pi-user-edit' },
    [AdQueryActivityKind.Call]: { label: 'Call', icon: 'pi pi-phone' },
    [AdQueryActivityKind.Note]: { label: 'Note', icon: 'pi pi-comment' },
    [AdQueryActivityKind.Classified]: { label: 'Classified', icon: 'pi pi-tag' },
    [AdQueryActivityKind.Converted]: { label: 'Made a lead', icon: 'pi pi-user-plus' },
    [AdQueryActivityKind.Junk]: { label: 'Junk', icon: 'pi pi-ban' },
    [AdQueryActivityKind.Reopened]: { label: 'Reopened', icon: 'pi pi-replay' },
    [AdQueryActivityKind.Scheduled]: { label: 'Follow-up set', icon: 'pi pi-clock' },
    [AdQueryActivityKind.Duplicate]: { label: 'Duplicate', icon: 'pi pi-clone' }
};
