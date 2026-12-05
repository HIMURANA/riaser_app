/** One row of the Registered Products list (GET /lead-registration). */
export interface LeadRegistrationRow {
    id: number;
    leadId: number;
    clientName: string;
    clientPhone: string | null;
    productId: number;
    propertyCode: string | null;
    houseNo: string | null;
    road: string | null;
    areaName: string | null;
    zoneName: string | null;
    sellerId: number;
    registrationAmount: number;
    commissionAmount: number;
    registeredAt: number;
    remarks: string | null;
}

export interface LeadRegistrationTotals {
    count: number;
    registrationAmount: number;
    commissionAmount: number;
}

export interface LeadRegistrationList {
    success: boolean;
    data: LeadRegistrationRow[];
    totals: LeadRegistrationTotals;
    message?: string;
}

export interface LeadRegistrationFilter {
    from: number | null;
    to: number | null;
    seller: number | null;
    search: string;
    /** Only the registration(s) of this lead. */
    leadId?: number;
}

/** Body of PUT /lead-registration: details for a lead registered before they were recorded. */
export interface LeadRegistrationCreate extends LeadRegistrationUpdate {
    lead_id: number;
}

/** Body of PATCH /lead-registration/{id}. */
export interface LeadRegistrationUpdate {
    product_id: number;
    registration_amount: number;
    commission_amount: number;
    registered_at: number | null;
    remarks: string | null;
}
