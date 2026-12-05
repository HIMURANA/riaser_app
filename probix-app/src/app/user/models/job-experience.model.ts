export interface JobExperience {
    id?: number;
    user_id: number;
    company_name?: string | null;
    company_address?: string | null;
    company_phone?: string | null;
    designation?: string | null;
    joining_date?: number | null;
    retirement_date?: number | null;
    is_verified?: boolean;
    verified_by?: number | null;
    verified_at?: number | null;
    created_at?: number;
}
