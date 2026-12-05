export type Gender = 'Male' | 'Female' | 'Other';
export type Religion = 'Islam' | 'Hinduism' | 'Christianity' | 'Buddhism' | 'Other';
export type MaritalStatus = 'Single' | 'Married' | 'Divorced' | 'Widowed';
export type BloodGroup = 'APositive' | 'ANegative' | 'BPositive' | 'BNegative' | 'ABPositive' | 'ABNegative' | 'OPositive' | 'ONegative';

export const GENDER_OPTIONS: { label: string; value: Gender }[] = [
    { label: 'Male', value: 'Male' },
    { label: 'Female', value: 'Female' },
    { label: 'Other', value: 'Other' }
];

export const RELIGION_OPTIONS: { label: string; value: Religion }[] = [
    { label: 'Islam', value: 'Islam' },
    { label: 'Hinduism', value: 'Hinduism' },
    { label: 'Christianity', value: 'Christianity' },
    { label: 'Buddhism', value: 'Buddhism' },
    { label: 'Other', value: 'Other' }
];

export const MARITAL_STATUS_OPTIONS: { label: string; value: MaritalStatus }[] = [
    { label: 'Single', value: 'Single' },
    { label: 'Married', value: 'Married' },
    { label: 'Divorced', value: 'Divorced' },
    { label: 'Widowed', value: 'Widowed' }
];

export const BLOOD_GROUP_OPTIONS: { label: string; value: BloodGroup }[] = [
    { label: 'A+', value: 'APositive' },
    { label: 'A-', value: 'ANegative' },
    { label: 'B+', value: 'BPositive' },
    { label: 'B-', value: 'BNegative' },
    { label: 'AB+', value: 'ABPositive' },
    { label: 'AB-', value: 'ABNegative' },
    { label: 'O+', value: 'OPositive' },
    { label: 'O-', value: 'ONegative' }
];

export interface PersonalInfo {
    id?: number;
    user_id: number;
    first_name?: string | null;
    last_name?: string | null;
    father_name?: string | null;
    father_phone?: string | null;
    father_nid?: string | null;
    father_nid_attachment?: string | null;
    mother_name?: string | null;
    mother_phone?: string | null;
    mother_nid?: string | null;
    mother_nid_attachment?: string | null;
    dob?: number | null;
    local_guardian_name?: string | null;
    local_guardian_phone?: string | null;
    gender?: Gender | null;
    religion?: Religion | null;
    marital_status?: MaritalStatus | null;
    national_id?: string | null;
    primary_mobile?: string | null;
    secondary_mobile?: string | null;
    nid_attachment?: string | null;
    emergency_contact?: string | null;
    blood_group?: BloodGroup | null;
    present_address?: string | null;
    permanent_address?: string | null;
    cv_attachment?: string | null;
}
