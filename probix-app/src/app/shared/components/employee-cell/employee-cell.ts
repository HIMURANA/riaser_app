import { CommonService } from '@/shared/services/common.service';
import { UsersStore } from '@/store/user/users.store';
import { Component, computed, inject, input } from '@angular/core';

/**
 * Employee identity block (avatar, name, employee id, role, branch · department) — the same look as
 * the Employee column of the attendance sheet. Looks the person up by id in the users store.
 */
@Component({
    selector: 'app-employee-cell',
    template: `
        <div class="employee-cell">
            <img [src]="emp().avatar" [alt]="emp().name" class="emp-avatar" onerror="this.src='https://ui-avatars.com/api/?name=U&background=6366f1&color=fff'" />
            <div class="emp-info">
                <span class="emp-name">{{ emp().name }}</span>
                <div class="emp-meta">
                    @if (emp().employeeId) {
                    <span class="meta-chip id-chip"><i class="pi pi-id-card"></i> {{ emp().employeeId }}</span>
                    }
                    <span class="meta-chip role-chip">{{ emp().designation }}</span>
                </div>
                <div class="emp-location">
                    <i class="pi pi-building"></i>
                    <span>{{ emp().branch }}</span>
                    @if (emp().department !== '—') {
                    <span class="loc-sep">·</span>
                    <span>{{ emp().department }}</span>
                    }
                </div>
            </div>
        </div>
    `,
    styles: `
        .employee-cell { display: flex; align-items: center; gap: 10px; padding: 0.25rem 0; }
        .emp-avatar { width: 38px; height: 38px; border-radius: 50%; object-fit: cover; flex-shrink: 0; border: 2px solid var(--surface-border, #e8eaf0); }
        .emp-info { display: flex; flex-direction: column; gap: 3px; min-width: 0; }
        .emp-name { font-weight: 600; font-size: 13px; color: var(--text-color, #1e293b); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
        .emp-meta { display: flex; align-items: center; gap: 4px; flex-wrap: wrap; }
        .meta-chip { display: inline-flex; align-items: center; gap: 3px; font-size: 10px; font-weight: 600; padding: 2px 6px; border-radius: 6px; letter-spacing: 0.02em; }
        .meta-chip i { font-size: 9px; }
        .id-chip { background: rgba(99, 102, 241, 0.1); color: #6366f1; }
        .role-chip { background: rgba(148, 163, 184, 0.15); color: #475569; }
        .emp-location { display: flex; align-items: center; gap: 4px; font-size: 11px; color: var(--text-color-secondary, #94a3b8); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
        .emp-location i { font-size: 10px; color: #a5b4fc; flex-shrink: 0; }
        .loc-sep { opacity: 0.5; }
    `
})
export class EmployeeCell {
    private usersStore = inject(UsersStore);
    private commonService = inject(CommonService);

    userId = input.required<number | null | undefined>();

    emp = computed(() => {
        const id = this.userId();
        const u = this.usersStore.users().find((x) => x.user?.id === id);
        const name = u?.user?.name ?? (id ? `User #${id}` : '—');
        const firstRole = u?.roles?.[0];
        return {
            name,
            employeeId: u?.user?.employeeId ?? null,
            avatar: this.commonService.getAvatarUrl(u?.user?.imgUrl, name, { size: 64, background: '6366f1', color: 'fff' }),
            designation: firstRole?.role?.name || 'Employee',
            department: firstRole?.role?.department?.name || '—',
            branch: firstRole?.branch?.name || '—'
        };
    });
}
