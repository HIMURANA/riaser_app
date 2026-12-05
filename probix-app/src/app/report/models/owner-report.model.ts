/** Owner acquisition report (GET api/owner-report): owners who want to list a property, from first call to property added. */

export interface OwnerSlice {
    received: number;
    called: number;
    waiting: number;
    overdue: number;
    sent: number;
    added: number;
    rejected: number;
    avgFirstCallMinutes: number | null;
}

export interface OwnerReportKpi {
    received: number;
    fromWebsite: number;
    fromAds: number;
    called: number;
    avgFirstCallMinutes: number | null;
    waiting: number;
    overdue: number;
    missed: number;
    sentToOnboarding: number;
    propertiesAdded: number;
    rejected: number;
    possibleDuplicates: number;
    conversionRate: number | null;
    avgHoursToOnboarding: number | null;
    avgDaysToProperty: number | null;
}

export interface OwnerReportCampaign {
    campaignId: number;
    name: string;
    currency: string | null;
    received: number;
    called: number;
    sent: number;
    added: number;
    rejected: number;
    spend: number;
    costPerOwner: number | null;
    costPerProperty: number | null;
}

export interface OwnerReportData {
    period: { from: string; to: string; bucket: 'day' | 'month' };
    seesAll: boolean;
    kpi: OwnerReportKpi;
    funnel: { stage: string; reached: number }[];
    bySource: { name: string; data: OwnerSlice }[];
    byCampaign: OwnerReportCampaign[];
    byCallCenter: { userId: number; name: string; data: OwnerSlice }[];
    byProductPerson: { userId: number; name: string; sent: number; added: number; waiting: number; avgDaysToProperty: number | null }[];
    trend: { date: string; received: number; added: number }[];
    overdue: { id: number; code: string; name: string; phone: string; source: string; assignee: string; dueAt: number; lateMinutes: number; neverCalled: boolean }[];
    stuck: { id: number; code: string; name: string; phone: string; productPerson: string; sentAt: number; waitingDays: number }[];
}
