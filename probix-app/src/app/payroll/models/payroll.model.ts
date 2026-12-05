export type PayHeadCategory = 'Allowance' | 'Deduction';
export type PayHeadCalculationType = 'Percentage' | 'Fixed' | 'SystemComputed' | 'Manual';
export type AdjustmentStatus = 'Pending' | 'Applied';
export type PayrollRunStatus = 'Draft' | 'Finalized';

export const CALCULATION_TYPE_OPTIONS: { label: string; value: PayHeadCalculationType }[] = [
    { label: 'Percentage of Gross', value: 'Percentage' },
    { label: 'Fixed Amount', value: 'Fixed' },
    { label: 'System Computed', value: 'SystemComputed' },
    { label: 'Manual (ad hoc)', value: 'Manual' }
];

export interface PayHeadType {
    id: number;
    name: string;
    category: PayHeadCategory;
    calculation_type: PayHeadCalculationType;
    default_percentage?: number | null;
    isSystemReserved: boolean;
    isActive: boolean;
    sort_order: number;
    description?: string | null;
}

export interface SalaryStructureItem {
    id?: number;
    salary_structure_id?: number;
    pay_head_type_id: number;
    percentage?: number | null;
    fixed_amount?: number | null;
    sort_order: number;
    payHeadType?: PayHeadType;
}

export interface SalaryStructure {
    id: number;
    name: string;
    user_id?: number | null;
    isDefault: boolean;
    isActive: boolean;
    items?: SalaryStructureItem[];
}

export interface EmployeeSalary {
    id: number;
    user_id: number;
    gross_salary: number;
    salary_structure_id?: number | null;
    effective_from: number;
    isActive: boolean;
    note?: string | null;
}

export interface PayrollAdjustment {
    id: number;
    user_id: number;
    pay_head_type_id: number;
    month: number;
    year: number;
    amount: number;
    reason: string;
    status: AdjustmentStatus;
    applied_payslip_id?: number | null;
    user?: any;
    payHeadType?: PayHeadType;
    createdAt?: number;
}

export interface PayrollRun {
    id: number;
    month: number;
    year: number;
    branch_id?: number | null;
    department_id?: number | null;
    status: PayrollRunStatus;
    generated_at: number;
    finalized_at?: number | null;
    finalized_by?: number | null;
    branch?: any;
    department?: any;
}

export interface PayslipLine {
    id?: number;
    payslip_id?: number;
    pay_head_type_id: number;
    line_type: PayHeadCategory;
    label: string;
    amount: number;
    source_adjustment_id?: number | null;
    note?: string | null;
}

export interface Payslip {
    id: number;
    payroll_run_id: number;
    user_id: number;
    month: number;
    year: number;
    gross_salary: number;
    calendar_days: number;
    working_days: number;
    present_days: number;
    paid_leave_days: number;
    absent_days: number;
    late_count: number;
    late_deduction_days: number;
    per_day_rate: number;
    total_earnings: number;
    total_deductions: number;
    net_pay: number;
    status: PayrollRunStatus;
    user?: any;
    lines?: PayslipLine[];
}

export const MONTH_OPTIONS: { label: string; value: number }[] = [
    { label: 'January', value: 1 },
    { label: 'February', value: 2 },
    { label: 'March', value: 3 },
    { label: 'April', value: 4 },
    { label: 'May', value: 5 },
    { label: 'June', value: 6 },
    { label: 'July', value: 7 },
    { label: 'August', value: 8 },
    { label: 'September', value: 9 },
    { label: 'October', value: 10 },
    { label: 'November', value: 11 },
    { label: 'December', value: 12 }
];
