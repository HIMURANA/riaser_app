export type SaleStatus = 'Draft' | 'Confirmed';
export type SaleCommissionParticipantType = 'SalePerson' | 'ProductPerson' | 'DataCollector' | 'LeadSourcePerson' | 'Individual' | 'Marketing' | 'Accounts' | 'HR' | 'Legal' | 'SupportStaff' | 'Manager' | 'CallCenter';

export interface SaleExpense {
    id?: number;
    sale_id?: number;
    label: string;
    amount: number;
}

export interface SaleIndividualCommission {
    id?: number;
    sale_id?: number;
    user_id: number;
    amount: number;
    note?: string | null;
    user?: { id: number; name: string } | null;
}

export interface Sale {
    id: number;
    product_id: number;
    month: number;
    year: number;
    sale_date: number;
    total_commission: number;
    net_commission: number;
    branch_id: number;
    sale_person_id: number;
    product_person_id?: number | null;
    data_collector_id?: number | null;
    lead_source_person_id?: number | null;
    call_center_person_id?: number | null;
    marketing_person_ids?: number[];
    accounts_person_id?: number | null;
    hr_person_id?: number | null;
    legal_person_id?: number | null;
    support_staff_person_ids?: number[];
    manager_id?: number | null;
    status: SaleStatus;
    confirmed_at?: number | null;
    confirmed_by?: number | null;
    note?: string | null;
    product?: {
        id: number;
        title?: string | null;
        propertyId?: string | null;
        purpose?: number;
        propertyTypeId?: number;
        houseNo?: string | null;
        road?: string | null;
        size?: string | null;
        landSize?: string | null;
        measurementUnit?: { id: number; name: string } | null;
        area?: { id: number; name: string } | null;
        zone?: { id: number; name: string } | null;
        city?: { id: number; name: string } | null;
    } | null;
    branch?: { id: number; name: string } | null;
    salePerson?: { id: number; name: string } | null;
    productPerson?: { id: number; name: string } | null;
    dataCollector?: { id: number; name: string } | null;
    leadSourcePerson?: { id: number; name: string } | null;
    callCenterPerson?: { id: number; name: string } | null;
    accountsPerson?: { id: number; name: string } | null;
    hrPerson?: { id: number; name: string } | null;
    legalPerson?: { id: number; name: string } | null;
    manager?: { id: number; name: string } | null;
    expenses?: SaleExpense[];
    individual_commissions?: SaleIndividualCommission[];
    marketing_persons?: { id: number; user_id: number; user?: { id: number; name: string } | null }[];
    support_staff_persons?: { id: number; user_id: number; user?: { id: number; name: string } | null }[];
}

export interface SaleCommissionEntry {
    id: number;
    sale_id: number;
    user_id: number;
    participant_type: SaleCommissionParticipantType;
    commission_rule_id?: number | null;
    percentage?: number | null;
    net_commission_base?: number | null;
    amount: number;
    month: number;
    year: number;
    status: 'Pending' | 'Applied';
    applied_payslip_id?: number | null;
    user?: { id: number; name: string } | null;
}

export const PARTICIPANT_LABELS: Record<string, string> = {
    SalePerson: 'Sale Person',
    ProductPerson: 'Product Person',
    DataCollector: 'Data Collector',
    LeadSourcePerson: 'Lead Source Person',
    Individual: 'Individual Bonus',
    Marketing: 'Marketing',
    Accounts: 'Accounts',
    HR: 'HR',
    Legal: 'Legal',
    SupportStaff: 'Support Staff',
    Manager: 'Manager',
    CallCenter: 'Call Center'
};
