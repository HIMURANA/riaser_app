// master-data.model.ts
export interface ApiResponse<T> {
    success: boolean;
    data: T;
    /** Set by the API when `success` is false. */
    message?: string;
}

export interface PaginatedResponse<T> {
    items: T[];
    totalCount: number;
    pageNumber: number;
    pageSize: number;
}

export interface Area {
    id: number;
    name: string;
    nameBn: string;
    contentKey?: string;
    serialNo: number;
    imageUrl?: string;
    cityId: number;
}

export interface Branch {
    id: number;
    name?: string;
    address?: string;
}

export interface City {
    id: number;
    name: string;
    nameBn: string;
    contentKey?: string;
    imageUrl?: string;
    districtId?: number;
}

export interface Department {
    id: number;
    name: string;
}

export interface DeveloperCompany {
    id: number;
    name: string;
    nameBn: string;
    serialNo: number;
}

export interface MeasurementUnit {
    id: number;
    name: string;
    shortName?: string;
    nameBn: string;
    shortNameBn: string;
    forLand: boolean;
    isDefault: boolean;
}

export interface Zone {
    id: number;
    name: string;
    nameBn: string;
    serialNo: number;
    imageUrl?: string;
    areaId: number;
}

export interface PropertyType {
    id: number;
    name: string;
    propertyCategory: PropertyCategory;
    isLand: boolean;
}

export enum PropertyCategory {
    Residential = 1,
    Commercial = 2
}

export interface MasterData {
    areas: Area[];
    branches: Branch[];
    cities: City[];
    departments: Department[];
    developerCompanies: DeveloperCompany[];
    measurementUnits: MeasurementUnit[];
    zones: Zone[];
    propertyTypes: PropertyType[];
    retrievedAt: number; // Unix timestamp
    version?: string;
}

export interface MasterDataState {
    items: MasterData;
    loading: boolean;
    errorMessage: string | undefined;
}
