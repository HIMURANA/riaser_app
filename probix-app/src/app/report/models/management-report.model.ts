/** Management report (GET api/management-report): every area of the business for a daily, weekly, monthly or custom period. */

export type ReportPeriodKey = 'daily' | 'weekly' | 'monthly' | 'custom';
export type TileTone = 'good' | 'warn' | 'bad' | 'neutral';

export interface ManagementReportQuery {
    period: ReportPeriodKey;
    fromDate?: string;
    toDate?: string;
    branchId?: number | null;
    sections?: string[];
}

export interface ReportTile {
    label: string;
    value: string;
    note: string | null;
    tone: TileTone;
}

export interface ReportTable {
    title: string;
    columns: string[];
    rows: string[][];
    textColumns: number;
    note: string | null;
    totals: string[] | null;
}

export interface ReportSection {
    key: string;
    title: string;
    intro: string | null;
    tiles: ReportTile[];
    tables: ReportTable[];
    highlights: string[];
    notes: string[];
}

export interface ManagementReportData {
    companyName: string;
    periodLabel: string;
    from: string;
    to: string;
    prevFrom: string;
    prevTo: string;
    branchName: string;
    generatedAt: string;
    sections: ReportSection[];
}

export interface ManagementReportResponse {
    success: boolean;
    data?: ManagementReportData;
    message?: string;
}

/** Section keys the API accepts; the order is the order in the PDF. */
export const MANAGEMENT_REPORT_SECTIONS: { key: string; label: string }[] = [
    { key: 'summary', label: 'Executive summary' },
    { key: 'sales', label: 'Sales' },
    { key: 'cost', label: 'Cost' },
    { key: 'marketing', label: 'Marketing vs leads' },
    { key: 'leads', label: 'Leads & follow-up' },
    { key: 'owners', label: 'Owner acquisition' },
    { key: 'attendance', label: 'Attendance' },
    { key: 'leave', label: 'Leave' },
    { key: 'collectors', label: 'Data collectors' },
    { key: 'care', label: 'Customer care' },
    { key: 'scorecard', label: 'Employee scorecard' }
];

/** WhatsApp delivery schedule (GET/PUT api/management-report/schedule). Numbers are shared with the daily attendance report. */
export interface ManagementSchedule {
    dailyEnabled: boolean;
    weeklyEnabled: boolean;
    monthlyEnabled: boolean;
    hour: number;
    /** 0 = Sunday ... 6 = Saturday. */
    weeklyDay: number;
    mdWhatsAppNumber: string | null;
    chairmanWhatsAppNumber: string | null;
    additionalNumbers: string | null;
}

export interface ApiResult<T = never> {
    success: boolean;
    message?: string;
    data?: T;
}
