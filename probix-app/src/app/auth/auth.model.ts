import { DataScope } from '@/core/models/permission.model';
export interface LoginRequest {
    phoneOrEmail: string;
    password: string;
}

export interface registerRequest {
    name: string;
    phone: string;
    email: string;
    password: string;
}

export interface SelectRoleRequest {
    user_id: string;
    role_id: string;
}

export interface AssignRoleRequest {
    user_id: number;
    branch_id: number;
    role_id: number;
}

export interface IDepartment {
    id: number;
    name: string;
}

export interface IDepartment {
    id: number;
    name: string;
}

export interface IBranch {
    id: number;
    name: string;
    address: string;
}

export interface IRole {
    id: number;
    name: string;
    accessLevel: number;
    departmentId: number;
    department: IDepartment;
}

export interface IUserRole {
    userId: number;
    roleId: number;
    role: IRole;
    branchId: number;
    branch: IBranch;
    assignBy?: number;
    assignAt?: number;
}

export interface IUser {
    id: number;
    name: string;
    employeeId: string | null;
    imgUrl: string | null;
    phone: string | null;
    email: string | null;
    isSuper: boolean;
    isActive?: boolean | null;
    dob?: number | null;
    joiningDate?: number | null;
    alternativePhone?: string | null;
    address?: string | null;
    isProfileVerified?: boolean;
    profileVerifiedBy?: number | null;
    profileVerifiedAt?: number | null;
}

export class UserRoles {
    constructor(
        public user: IUser,
        public roles: IUserRole[]
    ) {}
}

export interface IMenu {
    Id: number;
    role_id: number;
    serial: number;
    label: string;
    icon: string;
    content_key: string;

    menus: IMenuItem[];
}

export interface IMenuItem {
    Id: number;
    serial: number;
    label: string;
    icon: string;
    content_key: string;
    router_link: string;
    is_menu: boolean;
    /** id of the folder this item sits in (0 / missing = top level of its group) */
    parent_id?: number;

    is_read: boolean;
    is_write: boolean;
    is_delete: boolean;
    is_print: boolean;
    /** Rows the role sees for this feature: own, branch or all (Role Permission screen). */
    data_scope?: DataScope;
}
