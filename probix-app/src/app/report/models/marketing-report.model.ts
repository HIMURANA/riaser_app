export interface MarketingMember {
    userId: number;
    name: string;
    employeeId?: string | null;
    imgUrl?: string | null;
    role: string;
    branchId?: number | null;
    actions: number;
    activeDays: number;
    shoots: { scheduled: number; done: number; late: number };
    edits: { planned: number; done: number; overdue: number; lateDone: number; avgHours?: number | null };
    work: { planned: number; done: number; overdue: number; hours: number; quantity: number };
    queries: { assigned: number; contacted: number; overdue: number; missed: number; converted: number; junk: number; avgResponseMinutes?: number | null };
    followUps: { scheduled: number; done: number; overdue: number; slaOnTime: number; slaMissed: number; avgResponseMinutes?: number | null };
    entries: { products: number; leads: number; onboard: number };
    issues: number;
    lateIssues: number;
}

export interface MarketingException {
    type: string;
    memberId?: number | null;
    member?: string | null;
    title: string;
    detail?: string | null;
    dueAt: number;
    lateMinutes: number;
    refKind: 'query' | 'owner' | 'lead' | 'request' | 'work';
    refId: number;
}

export interface MarketingDailyCell {
    total: number;
    shoot: number;
    edit: number;
    work: number;
    query: number;
    followup: number;
    entry: number;
}

export interface MarketingWorkKind {
    kind: number;
    name: string;
    planned: number;
    done: number;
    quantity: number;
    hours: number;
}

export interface MarketingAdRow {
    campaignId: number;
    name: string;
    spend: number;
    impressions: number;
    clicks: number;
    submissions: number;
    queries: number;
    waiting: number;
    junk: number;
    leads: number;
    costPerQuery?: number | null;
    /** 1 = buyers ad (a lead is a CRM lead), 2 = owners ad (a lead is an owner who became a property). */
    goal?: number;
    crmLeads?: number;
    registrations?: number;
    costPerLead?: number | null;
    costPerRegistration?: number | null;
}

export interface MarketingReportData {
    period: { from: string; to: string };
    /** team = everyone, self = only the caller's own row */
    scope: 'team' | 'self';
    kpi: {
        members: number;
        activeMembers: number;
        actions: number;
        shootsDone: number;
        shootsLate: number;
        editsDone: number;
        editsOverdue: number;
        workDone: number;
        workOverdue: number;
        queriesAssigned: number;
        queriesOverdue: number;
        followUpsOverdue: number;
        slaMissed: number;
        issues: number;
        idleMembers: string[];
    };
    members: MarketingMember[];
    daily: { days: string[]; rows: { userId: number; cells: MarketingDailyCell[] }[] };
    workByKind: MarketingWorkKind[];
    exceptions: MarketingException[];
    issueCounts: Record<string, number>;
    ads?: { spend: number; clicks: number; submissions: number; queries: number; junk: number; leads: number; registrations?: number; campaigns: MarketingAdRow[] } | null;
}
