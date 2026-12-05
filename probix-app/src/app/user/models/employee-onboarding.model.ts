export interface EmployeeRoleInput {
    role_id: number;
    branch_id: number;
}

export interface EmployeeCreateRequest {
    name: string;
    phone: string;
    email: string;
    /** Empty = the server generates a temporary password. */
    password: string | null;
    employee_id: string | null;
    /** Date-only, Unix ms at UTC midnight. */
    joining_date: number | null;
    dob: number | null;
    alternative_phone: string | null;
    address: string | null;
    roles: EmployeeRoleInput[];
    gross_salary: number | null;
    candidate_id: number | null;
    send_welcome_email: boolean;
}

export interface EmployeeCreated {
    id: number;
    name: string;
    email: string;
    phone: string;
    /** Only present when the server generated it — shown once. */
    password: string | null;
    email_sent: boolean | null;
    email_error: string | null;
    /** Starting leave given to the employee (pro-rated for the joining year). */
    leave_balances: { leave_type: string; days: number }[];
}

/** Shape returned by GET /api/Role (camelCase, not the snake_case used by newer endpoints). */
export interface RoleOption {
    id: number;
    name: string;
    accessLevel: number;
    departmentId: number | null;
    department?: { id: number; name: string } | null;
}
