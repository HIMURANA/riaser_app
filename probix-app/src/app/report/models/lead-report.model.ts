export interface LeadReportKpi {
    newLeads: number;
    marketingLeads: number;
    salesLeads: number;
    otherLeads: number;
    assigned: number;
    unassigned: number;
    junk: number;
    hold: number;
    registrations: number;
    tokenAmount: number;
    conversionRate: number | null;
    junkRate: number | null;
    avgHoursToAssign: number | null;
    avgDaysToRegistration: number | null;
    followUpsScheduled: number;
    followUpsCompleted: number;
    followUpsOverdue: number;
    followUpsUpcoming: number;
    propertiesShown: number;
    slaOnTime: number;
    slaMissed: number;
}

export interface LeadReportFollowType {
    type: string;
    scheduled: number;
    completed: number;
}

export interface LeadReportFunnelStep {
    stage: string;
    reached: number;
}

export type LeadOriginGroup = 'Marketing' | 'Sales' | 'Other';

export interface LeadReportOrigin {
    userId: number;
    group: LeadOriginGroup;
    branchId: number | null;
    leads: number;
    assigned: number;
    junk: number;
    registration: number;
}

export interface LeadReportSource {
    sourceId: number;
    name: string;
    leads: number;
    marketing: number;
    sales: number;
    other: number;
    assigned: number;
    kyc: number;
    prospect: number;
    token: number;
    registration: number;
    junk: number;
}

export interface LeadReportSeller {
    userId: number;
    branchId: number | null;
    leadsAssigned: number;
    kyc: number;
    prospect: number;
    highProspect: number;
    token: number;
    registration: number;
    hold: number;
    junk: number;
    tokenAmount: number;
    calls: number;
    meetings: number;
    visits: number;
    media: number;
    otherActions: number;
    propertiesShown: number;
    followUpsScheduled: number;
    followUpsOverdue: number;
    slaOnTime: number;
    slaMissed: number;
    avgResponseMinutes: number | null;
}

export interface LeadReportCount {
    name: string;
    count: number;
}

export interface LeadReportRow {
    id: number;
    createdAt: number;
    clientName: string;
    sourceName: string;
    /** The Facebook ad the lead came from, when it began as a form query. */
    campaign?: string | null;
    purpose: string;
    area: string | null;
    createdBy: number;
    group: LeadOriginGroup;
    assignee: number | null;
    stage: string;
    lastActivityAt: number;
}

/** Facebook lead-form queries: people who filled an ad form, before a sales person takes them over as leads. */
export interface LeadReportQueries {
    received: number;
    called: number;
    waiting: number;
    overdue: number;
    missed: number;
    junk: number;
    madeLeads: number;
    prospect: number;
    avgFirstCallMinutes: number | null;
    leadsFromAds: number;
    registrationsFromAds: number;
    byCampaign: { campaignId: number; name: string; queries: number; called: number; junk: number; leads: number; registrations: number }[];
    byPerson: { userId: number; name: string; assigned: number; called: number; overdue: number; junk: number; leads: number; avgFirstCallMinutes: number | null }[];
}

/** Owners who want to list a property (website seller form and "Owners" ad campaigns): the call center's second queue. */
export interface LeadReportOwners {
    received: number;
    fromWebsite: number;
    fromAds: number;
    called: number;
    waiting: number;
    overdue: number;
    missed: number;
    sentToOnboarding: number;
    propertiesAdded: number;
    rejected: number;
    avgFirstCallMinutes: number | null;
}

export interface LeadReportData {
    period: { from: string; to: string; bucket: 'day' | 'month' };
    kpi: LeadReportKpi;
    followTypes: LeadReportFollowType[];
    funnel: LeadReportFunnelStep[];
    origins: LeadReportOrigin[];
    sources: LeadReportSource[];
    sellers: LeadReportSeller[];
    requirements: {
        byPurpose: LeadReportCount[];
        byPropertyType: LeadReportCount[];
        topAreas: LeadReportCount[];
        byClientType: LeadReportCount[];
    };
    queries: LeadReportQueries;
    owners: LeadReportOwners;
    trend: { date: string; marketing: number; sales: number; other: number }[];
    leads: LeadReportRow[];
}
