import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MenuItem, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogService, DynamicDialogModule, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { Menu, MenuModule } from 'primeng/menu';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { IUser, UserRoles } from '@/auth/auth.model';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';
import { utcMsToLocalDate } from '@/shared/utils/calendar-date.util';
import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { AssignRole } from '../assign-role/assign-role';
import { EditUserComponent } from '../edit-user/edit-user';

const API_BASE = environment.apiBaseUrl;
const NONE_BRANCH = 'No branch';
const NONE_DEPARTMENT = 'No department';

type StatusFilter = 'all' | 'active' | 'inactive';

interface RoleChip {
    roleName: string;
    departmentName: string | null;
    branchName: string | null;
    /** Kept in the shape the edit dialog expects. */
    accessLevel: number;
    branchAddress: string | null;
    assignAt: Date | '';
}

interface Employee {
    id: number;
    user: IUser;
    name: string;
    email: string | null;
    phone: string | null;
    employeeId: string | null;
    isSuper: boolean;
    isActive: boolean;
    imgUrl: string | null;
    joined: Date | null;
    roles: RoleChip[];
    branches: string[];
    departments: string[];
}

interface Bucket {
    name: string;
    count: number;
    percent: number;
}

/** Employee Overview: how many people work here, where, and in which department — and a clean list to act on. */
@Component({
    selector: 'app-user-list',
    imports: [CommonModule, FormsModule, ButtonModule, DynamicDialogModule, IconFieldModule, InputIconModule, InputTextModule, MenuModule, SelectModule, SkeletonModule, ToastModule],
    providers: [DialogService, MessageService],
    templateUrl: './user-list.html'
})
export class UserList {
    private userRoleStore = inject(UserRoleStore);
    private router = inject(Router);
    private menuStore = inject(MenuStore);
    private dialogService = inject(DialogService);
    private messageService = inject(MessageService);

    rowMenu = viewChild.required<Menu>('rowMenu');

    apiUrl = (path: string) => `${API_BASE}/user/${path}`;
    ref: DynamicDialogRef | undefined;

    users = httpResource<ApiResponse<UserRoles[]>>(() => this.apiUrl('list'));

    // filters + paging
    search = signal('');
    statusFilter = signal<StatusFilter>('all');
    branchFilter = signal<string | null>(null);
    departmentFilter = signal<string | null>(null);
    menuItems = signal<MenuItem[]>([]);

    // ── Permissions ──
    get isAdminOrHR(): boolean {
        const user = this.userRoleStore.user();
        if (user?.isSuper) return true;
        const roles = this.userRoleStore.roles();
        return roles?.some((r: any) => r.role?.accessLevel > 0 && r.role?.name === 'HR Executive') || false;
    }

    canAddEmployee(): boolean {
        return this.menuStore.hasPermission(ContentKeyEnum.AddEmployee, PermissionEnum.Write) || this.menuStore.hasPermission(ContentKeyEnum.UserManagement, PermissionEnum.Write);
    }

    canAssignRole(): boolean {
        return this.canAddEmployee() || !!this.userRoleStore.user()?.isSuper;
    }

    // ── Data ──
    employees = computed<Employee[]>(() => {
        const list = this.users.value()?.data ?? [];
        return list.map((item) => {
            const roles: RoleChip[] = item.roles.map((r) => ({
                roleName: r.role.name,
                accessLevel: r.role.accessLevel,
                departmentName: r.role?.department?.name ?? null,
                branchName: r?.branch?.name || null,
                branchAddress: r?.branch?.address || null,
                // Stored as Unix ms by newer code and seconds by older rows.
                assignAt: r.assignAt ? new Date(r.assignAt > 1e12 ? r.assignAt : r.assignAt * 1000) : ''
            }));
            const u = item.user;
            return {
                id: u.id,
                user: u,
                name: u.name,
                email: u.email,
                phone: u.phone,
                employeeId: u.employeeId,
                isSuper: !!u.isSuper,
                isActive: u.isActive !== false,
                imgUrl: u.imgUrl ? (u.imgUrl.startsWith('http') ? u.imgUrl : `${API_BASE.replace('/api', '')}/uploads/${u.imgUrl}`) : null,
                joined: u.joiningDate ? utcMsToLocalDate(u.joiningDate) : null,
                roles,
                branches: [...new Set(roles.map((r) => r.branchName).filter((b): b is string => !!b))],
                departments: [...new Set(roles.map((r) => r.departmentName).filter((d): d is string => !!d))]
            };
        });
    });

    stats = computed(() => {
        const all = this.employees();
        return { total: all.length, active: all.filter((e) => e.isActive).length, inactive: all.filter((e) => !e.isActive).length };
    });

    /** Employees can hold roles in several branches/departments, so a person is counted once in each one they belong to. */
    private bucketsOf(pick: (e: Employee) => string[], none: string): Bucket[] {
        const all = this.employees();
        const map = new Map<string, number>();
        for (const e of all) {
            const names = pick(e);
            for (const n of names.length ? names : [none]) map.set(n, (map.get(n) ?? 0) + 1);
        }
        const total = Math.max(all.length, 1);
        return [...map.entries()].map(([name, count]) => ({ name, count, percent: Math.round((count / total) * 100) })).sort((a, b) => b.count - a.count || a.name.localeCompare(b.name));
    }

    branchBuckets = computed(() => this.bucketsOf((e) => e.branches, NONE_BRANCH));
    departmentBuckets = computed(() => this.bucketsOf((e) => e.departments, NONE_DEPARTMENT));

    branchOptions = computed(() => [{ label: 'All branches', value: null as string | null }, ...this.branchBuckets().map((b) => ({ label: `${b.name} (${b.count})`, value: b.name as string | null }))]);
    departmentOptions = computed(() => [{ label: 'All departments', value: null as string | null }, ...this.departmentBuckets().map((d) => ({ label: `${d.name} (${d.count})`, value: d.name as string | null }))]);

    filtered = computed(() => {
        const term = this.search().trim().toLowerCase();
        const status = this.statusFilter();
        const branch = this.branchFilter();
        const dept = this.departmentFilter();
        return this.employees().filter((e) => {
            if (status === 'active' && !e.isActive) return false;
            if (status === 'inactive' && e.isActive) return false;
            if (branch && !(branch === NONE_BRANCH ? e.branches.length === 0 : e.branches.includes(branch))) return false;
            if (dept && !(dept === NONE_DEPARTMENT ? e.departments.length === 0 : e.departments.includes(dept))) return false;
            if (!term) return true;
            return [e.name, e.email, e.phone, e.employeeId, ...e.roles.map((r) => r.roleName)].some((v) => (v ?? '').toLowerCase().includes(term));
        });
    });

    hasFilters = computed(() => !!this.search().trim() || this.statusFilter() !== 'all' || !!this.branchFilter() || !!this.departmentFilter());

    // ── Filter actions (always return to page 1) ──
    setSearch(value: string) {
        this.search.set(value);
    }
    setStatus(value: StatusFilter) {
        this.statusFilter.set(value);
    }
    setBranch(value: string | null) {
        this.branchFilter.set(value);
    }
    setDepartment(value: string | null) {
        this.departmentFilter.set(value);
    }
    clearFilters() {
        this.search.set('');
        this.statusFilter.set('all');
        this.branchFilter.set(null);
        this.departmentFilter.set(null);
    }

    /** Clicking a bar in the branch/department summary filters the list below. */
    pickBranch(name: string) {
        this.setBranch(this.branchFilter() === name ? null : name);
    }
    pickDepartment(name: string) {
        this.setDepartment(this.departmentFilter() === name ? null : name);
    }

    // ── Row actions ──
    addEmployee() {
        this.router.navigate(['/profile/create']);
    }

    viewProfile(e: Employee) {
        this.router.navigate(['/profile', e.id]);
    }

    /** The secondary actions live in one tidy menu instead of a row of buttons. */
    openMenu(event: Event, e: Employee) {
        const items: MenuItem[] = [];
        if (this.isAdminOrHR) items.push({ label: 'Edit information', icon: 'pi pi-user-edit', command: () => this.editUser(e) });
        if (this.canAssignRole() && !e.isSuper) items.push({ label: 'Add role', icon: 'pi pi-shield', command: () => this.addRole(e) });
        if (!items.length) return;
        this.menuItems.set(items);
        this.rowMenu().toggle(event);
    }

    hasMenu(e: Employee): boolean {
        return this.isAdminOrHR || (this.canAssignRole() && !e.isSuper);
    }

    private addRole(e: Employee) {
        this.ref = this.dialogService.open(AssignRole, { closable: false, data: e.user });
        this.ref?.onClose.subscribe(() => this.users.reload());
    }

    private editUser(e: Employee) {
        this.ref = this.dialogService.open(EditUserComponent, {
            data: { user: e.user, roles: e.roles },
            width: '480px',
            breakpoints: { '768px': '95vw' },
            closable: true,
            showHeader: false,
            contentStyle: { overflow: 'hidden', padding: '0', 'border-radius': '12px' }
        });

        this.ref?.onClose.subscribe((updatedUser) => {
            if (updatedUser) {
                this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Employee updated successfully' });
                this.users.reload();
            }
        });
    }

    initials(name: string): string {
        const parts = name.trim().split(/\s+/).filter(Boolean);
        return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase() || '?';
    }
}
