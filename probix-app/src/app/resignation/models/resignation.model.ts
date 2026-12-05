export type EResignationStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';

export interface Resignation {
    id: number;
    user_id: number;
    last_working_date: number; // Unix ms
    reason: string;
    status: EResignationStatus;
    reviewed_by?: number | null;
    reviewed_at?: number | null; // Unix ms
    review_note?: string | null;
    createdAt?: number | null; // Unix ms — when applied
    user?: { id: number; name: string; imgUrl?: string | null; employeeId?: string | null } | null;
}

export interface ResignationApplyRequest {
    user_id: number;
    last_working_date: number; // Unix ms
    reason: string;
}
