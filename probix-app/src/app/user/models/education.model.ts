export type EducationLevel = 'Ssc' | 'HscOrDiploma' | 'HonoursOrDegree' | 'Masters';
export type EducationBoard = 'Dhaka' | 'Rajshahi' | 'Comilla' | 'Jessore' | 'Chittagong' | 'Barisal' | 'Sylhet' | 'Dinajpur' | 'Mymensingh' | 'Madrasah' | 'Technical' | 'Other';

export const EDUCATION_LEVEL_OPTIONS: { label: string; value: EducationLevel }[] = [
    { label: 'SSC', value: 'Ssc' },
    { label: 'HSC / Diploma', value: 'HscOrDiploma' },
    { label: "Honour's / Degree", value: 'HonoursOrDegree' },
    { label: 'Masters', value: 'Masters' }
];

// Board only applies to SSC and HSC/Diploma levels.
export const BOARD_APPLICABLE_LEVELS: EducationLevel[] = ['Ssc', 'HscOrDiploma'];

export const EDUCATION_BOARD_OPTIONS: { label: string; value: EducationBoard }[] = [
    { label: 'Dhaka', value: 'Dhaka' },
    { label: 'Rajshahi', value: 'Rajshahi' },
    { label: 'Comilla', value: 'Comilla' },
    { label: 'Jessore', value: 'Jessore' },
    { label: 'Chittagong', value: 'Chittagong' },
    { label: 'Barisal', value: 'Barisal' },
    { label: 'Sylhet', value: 'Sylhet' },
    { label: 'Dinajpur', value: 'Dinajpur' },
    { label: 'Mymensingh', value: 'Mymensingh' },
    { label: 'Madrasah', value: 'Madrasah' },
    { label: 'Technical (BTEB)', value: 'Technical' },
    { label: 'Other', value: 'Other' }
];

export interface Education {
    id?: number;
    user_id: number;
    level: EducationLevel;
    board?: EducationBoard | null;
    major_or_group?: string | null;
    institute_name?: string | null;
    year_of_passing?: number | null;
    result?: string | null;
    certificate_attachment?: string | null;
    additional_achievement?: string | null;
    additional_achievement_attachment?: string | null;
    created_at?: number;
}
