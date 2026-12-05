import { Component, effect, EventEmitter, inject, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';

import { MasterDataStore } from '@/store/master/master-data.store';
import { UsersStore } from '@/store/user/users.store';

import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { ButtonModule } from 'primeng/button';
import dayjs from 'dayjs';

@Component({
    selector: 'app-global-filter',
    standalone: true,
    imports: [CommonModule, FormsModule, ReactiveFormsModule, SelectModule, DatePickerModule, ButtonModule],
    templateUrl: './global-filter.html',
    styleUrl: './global-filter.scss'
})
export class GlobalFilterComponent {
    @Input() layout: 'row' | 'column' = 'row';
    @Input() allowedRoles: string[] | null = null;
    @Output() filterChanged = new EventEmitter<{ startDate: Date | null; endDate: Date | null; branchId: number | null; roleId: number | null; userId: number | null } | null>();

    // To handle date range display
    get dateRangeDisplay(): string {
        const raw = this.filterForm.getRawValue();
        if (raw.datePreset === 'custom' && raw.dateRange && raw.dateRange[0]) {
            const start = dayjs(raw.dateRange[0]).format('MMM D, YYYY');
            const end = raw.dateRange[1] ? dayjs(raw.dateRange[1]).format('MMM D, YYYY') : '';
            return end ? `${start} - ${end}` : start;
        } else if (raw.datePreset === 'today') {
            return dayjs().format('MMM D, YYYY');
        } else if (raw.datePreset === 'thisWeek') {
            return `${dayjs().startOf('week').format('MMM D')} - ${dayjs().endOf('week').format('MMM D, YYYY')}`;
        } else if (raw.datePreset === 'thisMonth') {
            return `${dayjs().startOf('month').format('MMM D')} - ${dayjs().endOf('month').format('MMM D, YYYY')}`;
        }
        return '';
    }

    masterDataStore = inject(MasterDataStore);
    usersStore = inject(UsersStore);

    filterForm: FormGroup;

    datePresets = [
        { label: 'Today', value: 'today' },
        { label: 'This Week', value: 'thisWeek' },
        { label: 'This Month', value: 'thisMonth' },
        { label: 'Custom Range', value: 'custom' }
    ];

    branches: { label: string; value: number }[] = [];
    roles: { label: string; value: number }[] = [];
    users: { label: string; value: number }[] = [];
    allUsers: any[] = [];

    constructor(private fb: FormBuilder) {
        this.filterForm = this.fb.group({
            datePreset: ['thisMonth'],
            dateRange: [null],
            branchId: [null],
            roleId: [null],
            userId: [null]
        });

        effect(() => {
            this.usersStore.load();
            this.branches = this.masterDataStore.items().branches.map((b) => ({ label: b.name || '', value: b.id }));

            const storeUsers = this.usersStore.users();
            if (Array.isArray(storeUsers)) {
                this.allUsers = storeUsers.filter((u: any) => u.user?.isActive !== false);

                const uniqueRoles = new Map<number, any>();
                this.allUsers.forEach((u) => {
                    if (Array.isArray(u.roles)) {
                        u.roles.forEach((r: any) => {
                            if (r.role && r.role.id) {
                                uniqueRoles.set(r.role.id, r.role);
                            }
                        });
                    }
                });
                this.rebuildRoles(uniqueRoles);

                this.filterUsers();
            }
        });

        this.filterForm.get('branchId')?.valueChanges.subscribe(() => this.filterUsers());
        this.filterForm.get('roleId')?.valueChanges.subscribe(() => this.filterUsers());

        // Clear the custom date range if the preset changes from custom to something else
        this.filterForm.get('datePreset')?.valueChanges.subscribe((val) => {
            if (val !== 'custom') {
                this.filterForm.get('dateRange')?.setValue(null);
            }
        });
    }

    ngOnChanges() {
        // If allowedRoles changes from parent, rebuild the roles dropdown
        if (this.allUsers && this.allUsers.length > 0) {
            const uniqueRoles = new Map<number, any>();
            this.allUsers.forEach((u) => {
                if (Array.isArray(u.roles)) {
                    u.roles.forEach((r: any) => {
                        if (r.role && r.role.id) {
                            uniqueRoles.set(r.role.id, r.role);
                        }
                    });
                }
            });
            this.rebuildRoles(uniqueRoles);
            this.filterUsers();
        }
    }

    ngOnInit() {
        // Emit initial filter values specifically requested by the new daily report design
        setTimeout(() => this.applyFilter(), 0);
    }

    private rebuildRoles(uniqueRoles: Map<number, any>) {
        const defaultAllowedRoles = ['sale', 'product', 'collector', 'customer', 'qc'];
        const rolesToAllow = this.allowedRoles || defaultAllowedRoles;

        this.roles = Array.from(uniqueRoles.values())
            .filter((r) => r.name && rolesToAllow.some((allowed) => r.name.toLowerCase().includes(allowed)))
            .map((r: any) => ({ label: r.name, value: r.id }));

        if (this.roles.length === 1) {
            const currentRoleId = this.filterForm.get('roleId')?.value;
            if (currentRoleId !== this.roles[0].value) {
                this.filterForm.get('roleId')?.setValue(this.roles[0].value, { emitEvent: false });
            }
        } else {
            // If we switch tabs and the old role is no longer allowed, clear it
            const currentRoleId = this.filterForm.get('roleId')?.value;
            if (currentRoleId && !this.roles.some((r) => r.value === currentRoleId)) {
                this.filterForm.get('roleId')?.setValue(null, { emitEvent: false });
            }
        }
    }

    filterUsers() {
        const bId = this.filterForm.get('branchId')?.value;
        const rId = this.filterForm.get('roleId')?.value;

        if (!rId) {
            this.users = [];
            this.filterForm.get('userId')?.setValue(null, { emitEvent: false });
            return;
        }

        let filtered = this.allUsers;

        if (bId || rId) {
            filtered = filtered.filter((u) => {
                return u.roles?.some((r: any) => {
                    let matches = true;
                    if (bId) matches = matches && r.branchId === bId;
                    if (rId) matches = matches && (r.roleId === rId || r.role?.id === rId);
                    return matches;
                });
            });
        }

        this.users = filtered.map((u) => ({ label: u.user.name, value: u.user.id }));

        // Clear user selection if previously selected user is no longer in the filtered list
        const currentUserId = this.filterForm.get('userId')?.value;
        if (currentUserId && !this.users.some((u) => u.value === currentUserId)) {
            this.filterForm.get('userId')?.setValue(null, { emitEvent: false });
        }
    }

    applyFilter() {
        const raw = this.filterForm.getRawValue();
        let startDate: Date | null = null;
        let endDate: Date | null = null;

        if (raw.datePreset) {
            if (raw.datePreset === 'today') {
                startDate = dayjs().startOf('day').toDate();
                endDate = dayjs().endOf('day').toDate();
            } else if (raw.datePreset === 'thisWeek') {
                startDate = dayjs().startOf('week').toDate();
                endDate = dayjs().endOf('day').toDate(); // until current time/end of day
            } else if (raw.datePreset === 'thisMonth') {
                startDate = dayjs().startOf('month').toDate();
                endDate = dayjs().endOf('day').toDate(); // until current time/end of day
            } else if (raw.datePreset === 'custom' && raw.dateRange && raw.dateRange.length === 2 && raw.dateRange[1]) {
                // PrimeNG Calendar array: [Start Date, End Date]
                startDate = dayjs(raw.dateRange[0]).startOf('day').toDate();
                endDate = dayjs(raw.dateRange[1]).endOf('day').toDate();
            }
        }

        this.filterChanged.emit({
            startDate,
            endDate,
            branchId: raw.branchId,
            roleId: raw.roleId,
            userId: raw.userId
        });
    }

    clearFilter() {
        this.filterForm.reset();
        this.filterChanged.emit(null);
    }
}
