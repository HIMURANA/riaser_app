export type CommissionParticipantType = 'SalePerson' | 'ProductPerson' | 'DataCollector' | 'LeadSourcePerson' | 'Marketing' | 'Accounts' | 'HR' | 'Legal' | 'SupportStaff' | 'Manager' | 'CallCenter';

export const PARTICIPANT_TYPE_OPTIONS: { label: string; value: CommissionParticipantType }[] = [
    { label: 'Sale Person', value: 'SalePerson' },
    { label: 'Product Person', value: 'ProductPerson' },
    { label: 'Data Collector', value: 'DataCollector' },
    { label: 'Lead Source Person', value: 'LeadSourcePerson' },
    { label: 'Marketing', value: 'Marketing' },
    { label: 'Accounts', value: 'Accounts' },
    { label: 'HR', value: 'HR' },
    { label: 'Legal', value: 'Legal' },
    { label: 'Support Staff', value: 'SupportStaff' },
    { label: 'Manager', value: 'Manager' },
    { label: 'Call Center', value: 'CallCenter' }
];

export type CommissionScope = 'individual' | 'role_department' | 'role_only' | 'department_only';

export const SCOPE_OPTIONS: { label: string; value: CommissionScope }[] = [
    { label: 'Specific Individual (overrides everything)', value: 'individual' },
    { label: 'Role + Department', value: 'role_department' },
    { label: 'Role only', value: 'role_only' },
    { label: 'Department only', value: 'department_only' }
];

export type CommissionMode = 'Percentage' | 'FixedAmount';

export const MODE_OPTIONS: { label: string; value: CommissionMode }[] = [
    { label: 'Percentage of Profit', value: 'Percentage' },
    { label: 'Fixed Amount per Sale', value: 'FixedAmount' }
];

export interface CommissionRule {
    id: number;
    participant_type: CommissionParticipantType;
    role_id?: number | null;
    department_id?: number | null;
    user_id?: number | null;
    purpose?: number | null;
    mode: CommissionMode;
    percentage?: number | null;
    fixed_amount?: number | null;
    self_generated_bonus_percentage?: number | null;
    isActive: boolean;
    description?: string | null;
    role?: { id: number; name: string } | null;
    department?: { id: number; name: string } | null;
    user?: { id: number; name: string } | null;
    createdAt?: number;
}

export interface Role {
    id: number;
    name: string;
    accessLevel: number;
    departmentId?: number | null;
}

/** Matches backend PurposeType: Sell = 1, Rent = 2, Land = 3. */
export const PURPOSE_OPTIONS: { label: string; value: number }[] = [
    { label: 'Sell', value: 1 },
    { label: 'Rent', value: 2 },
    { label: 'Land', value: 3 }
];

/** Same as PURPOSE_OPTIONS plus a "wildcard" null option, for contexts (like the Commission Rule editor) where a rule can apply to every purpose. */
export const PURPOSE_OPTIONS_WITH_ALL: { label: string; value: number | null }[] = [{ label: 'All Purposes', value: null }, ...PURPOSE_OPTIONS];

export interface SalesCountTier {
    id: number;
    participant_type: CommissionParticipantType;
    purpose?: number | null;
    min_ordinal: number;
    max_ordinal?: number | null;
    percentage: number;
    flat_bonus_amount?: number | null;
    isActive: boolean;
}

export interface LandProfitBonusTier {
    id: number;
    min_profit: number;
    max_profit?: number | null;
    bonus_amount: number;
    isActive: boolean;
}

export interface MonthlyTarget {
    id: number;
    purpose: number;
    branch_id?: number | null;
    branch?: { id: number; name: string } | null;
    target_amount: number;
    effective_from: number;
    isActive: boolean;
}
