export interface SalesReportKpi {
    salesCount: number;
    draftCount: number;
    totalCommission: number;
    netCommission: number;
    dealValue: number;
    avgCommission: number;
    sellCount: number;
    rentCount: number;
    landCount: number;
    leadsAssigned: number;
    followUpsTotal: number;
    followUpsCompleted: number;
    followUpsOverdue: number;
    tokenAmount: number;
    registrations: number;
}

export interface SalesReportSeller {
    userId: number;
    branchId: number | null;
    salesCount: number;
    sellCount: number;
    rentCount: number;
    landCount: number;
    draftCount: number;
    totalCommission: number;
    netCommission: number;
    dealValue: number;
    personalCommission: number;
    /** Prorated equal share of the branch monthly target for the period. */
    targetShare: number;
    targetPct: number | null;
    leadsAssigned: number;
    conversionRate: number | null;
    kyc: number;
    prospect: number;
    highProspect: number;
    token: number;
    registration: number;
    hold: number;
    junk: number;
    tokenAmount: number;
    followUpsTotal: number;
    followUpsCompleted: number;
    followUpsOnTime: number;
    followUpsOverdue: number;
    followUpsUpcoming: number;
    followUpRate: number | null;
    slaOnTime: number;
    slaMissed: number;
    avgResponseMinutes: number | null;
}

export interface SalesReportTarget {
    year: number;
    month: number;
    branchId: number;
    purpose: 'Sell' | 'Rent' | 'Land';
    target: number;
    achieved: number;
}

export interface SalesReportTrendPoint {
    date: string;
    salesCount: number;
    commission: number;
}

export interface SalesReportBranch {
    branchId: number;
    name: string | null;
    salesCount: number;
    totalCommission: number;
    netCommission: number;
}

export interface SalesReportDeal {
    id: number;
    saleDate: number;
    title: string | null;
    propertyCode: string | null;
    purpose: string;
    branchId: number;
    salePersonId: number;
    totalCommission: number;
    netCommission: number;
    dealValue: number;
    status: 'Draft' | 'Confirmed';
}

export interface SalesReportData {
    period: { from: string; to: string; bucket: 'day' | 'month' };
    kpi: SalesReportKpi;
    sellers: SalesReportSeller[];
    targets: SalesReportTarget[];
    trend: SalesReportTrendPoint[];
    branches: SalesReportBranch[];
    deals: SalesReportDeal[];
}
