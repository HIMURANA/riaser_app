export type ProductHealth = 'Good' | 'Watch' | 'Attention';

export interface ProductReportKpi {
    collected: number;
    approvedForListing: number;
    onboarded: number;
    rejected: number;
    soldOut: number;
    totalProducts: number;
    liveInventory: number;
    inPipeline: number;
    stuck: number;
    unassigned: number;
    avgDaysToApproval: number | null;
    avgDaysToOnboard: number | null;
    avgDaysToSell: number | null;
    followUpsDue: number;
    followUpsDone: number;
    followUpsMissed: number;
    followUpsBacklog: number;
}

export interface ProductReportBucket {
    label: string;
    count: number;
}

export interface ProductReportCount {
    name: string;
    count: number;
}

export interface ProductReportArea {
    city: string;
    area: string;
    count: number;
    sell: number;
    rent: number;
    land: number;
    avgPrice: number | null;
    avgSqft: number | null;
    avgPricePerSqft: number | null;
}

export interface ProductReportInventory {
    total: number;
    byPurpose: ProductReportCount[];
    byCity: ProductReportCount[];
    byType: ProductReportCount[];
    areas: ProductReportArea[];
    sqftBuckets: ProductReportBucket[];
    landBuckets: ProductReportBucket[];
    salePriceBuckets: ProductReportBucket[];
    rentPriceBuckets: ProductReportBucket[];
    missingPrice: number;
    missingSize: number;
}

export interface ProductReportPerson {
    userId: number;
    branchId: number | null;
    assignedTotal: number;
    newAssigned: number;
    openProducts: number;
    stuck: number;
    live: number;
    actions: number;
    productsTouched: number;
    onboarded: number;
    rejected: number;
    soldOut: number;
    followUpsDue: number;
    followUpsDone: number;
    followUpsMissed: number;
    followUpsOnTime: number;
    followUpsBacklog: number;
    calls: number;
    visits: number;
    meetings: number;
    media: number;
    lastActivityAt: number | null;
    daysSinceActivity: number | null;
    flags: string[];
    health: ProductHealth;
}

export interface ProductReportCollector {
    userId: number;
    branchId: number | null;
    collected: number;
    perDay: number;
    approved: number;
    rejected: number;
    pendingApproval: number;
    approvalRate: number | null;
    onboarded: number;
    soldOut: number;
    totalCollected: number;
    liveNow: number;
    avgDaysToApproval: number | null;
    lastCollectedAt: number | null;
    daysSinceCollected: number | null;
    flags: string[];
    health: ProductHealth;
}

export interface ProductReportFollowType {
    type: string;
    due: number;
    done: number;
    missed: number;
}

export interface ProductReportMissed {
    productId: number;
    code: string | null;
    title: string | null;
    area: string | null;
    purpose: string;
    personId: number | null;
    dcId: number;
    type: string;
    dueAt: number;
    daysOverdue: number;
}

export interface ProductReportSold {
    productId: number;
    code: string | null;
    title: string | null;
    area: string | null;
    purpose: string;
    price: number | null;
    sqft: number | null;
    personId: number | null;
    dcId: number;
    soldAt: number;
    daysOnMarket: number | null;
}

export interface ProductReportPipelineRow {
    productId: number;
    code: string | null;
    title: string | null;
    area: string | null;
    purpose: string;
    stage: string;
    daysInStage: number;
    personId: number | null;
    dcId: number;
    createdAt: number;
    isStuck: boolean;
}

export interface ProductReportData {
    period: { from: string; to: string; bucket: 'day' | 'month'; stuckDays: number };
    kpi: ProductReportKpi;
    stages: { stage: string; count: number }[];
    funnel: { stage: string; reached: number }[];
    inventory: ProductReportInventory;
    persons: ProductReportPerson[];
    collectors: ProductReportCollector[];
    followTypes: ProductReportFollowType[];
    missedFollowUps: ProductReportMissed[];
    sold: ProductReportSold[];
    pipeline: ProductReportPipelineRow[];
    trend: { date: string; collected: number; onboarded: number; soldOut: number }[];
}
