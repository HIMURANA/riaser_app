export enum LeadSlaStatus {
    Pending = 0,
    FollowedUp = 1,
    Missed = 2,
    Superseded = 3
}

export interface LeadSlaSummaryRow {
    userId: number;
    totalAssigned: number;
    followedUp: number;
    missed: number;
    pending: number;
    /** Assignments with a measured response time (the base of the average). */
    responded: number;
    /** Average office minutes between assignment and first follow-up. */
    avgResponseMinutes: number | null;
}

export interface LeadSlaMissedRow {
    id: number;
    leadId: number;
    clientName: string | null;
    assignedTo: number;
    assignedAt: number;
    dueAt: number;
    missedAt: number;
    /** Set when the seller did follow up, but after the deadline. */
    followedUpAt: number | null;
    /** Assignment predates the SLA feature (judged from history; not removed from the seller). */
    isHistorical: boolean;
    limitMinutes: number;
}
