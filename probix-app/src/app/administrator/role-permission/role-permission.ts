import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { InputTextModule } from 'primeng/inputtext';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { MenuStore } from '@/store/user/menu.store';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { environment } from '@/environments/environment';
import { ApiResponse } from '@/website-management/services/faq.service';

interface Role {
    id: number;
    name: string;
}
interface MenuRow {
    id: number;
    name: string;
    group_id: number;
    parent_id: number;
    serial_no: number;
    content_key: string | null;
    route: string | null;
    is_menu: boolean;
    is_folder: boolean;
}
interface Access {
    menu_id: number;
    is_read: boolean;
    is_write: boolean;
    is_delete: boolean;
    is_print: boolean;
}
interface Payload {
    roles: Role[];
    groups: { id: number; name: string; serial_no: number }[];
    menus: MenuRow[];
    access: Access[];
}
type Flag = 'is_read' | 'is_write' | 'is_delete' | 'is_print';

/** One line of the permission table: a group heading, a folder (bulk switch for what is inside) or a screen. */
interface Line {
    kind: 'group' | 'folder' | 'screen';
    depth: number;
    id: number;
    name: string;
    hint: string;
    /** ids of the screens this line controls (itself for a screen) */
    screens: number[];
}

const FLAGS: { key: Flag; label: string; help: string }[] = [
    { key: 'is_read', label: 'See', help: 'The screen shows in the menu and can be opened.' },
    { key: 'is_write', label: 'Add / edit', help: 'Can add and change records on the screen.' },
    { key: 'is_delete', label: 'Delete', help: 'Can delete records on the screen.' },
    { key: 'is_print', label: 'Print / export', help: 'Can print or export from the screen.' }
];

/**
 * Role Permission: choose a role, tick what it may do on each screen. The menu is built from these rows when a person signs in,
 * so a change reaches them the next time they sign in. Saving only touches the role chosen here.
 */
@Component({
    selector: 'app-role-permission',
    imports: [CommonModule, FormsModule, ButtonModule, SelectModule, CheckboxModule, InputTextModule, IconFieldModule, InputIconModule, ToastModule, ConfirmDialogModule, PageGuideComponent],
    providers: [MessageService, ConfirmationService],
    templateUrl: './role-permission.html'
})
export class RolePermission implements OnInit {
    private http = inject(HttpClient);
    private message = inject(MessageService);
    private confirmation = inject(ConfirmationService);
    menuStore = inject(MenuStore);

    readonly flags = FLAGS;
    roles: Role[] = [];
    roleId: number | null = null;
    private data: Payload | null = null;
    /** current ticks per screen id */
    state = new Map<number, Record<Flag, boolean>>();
    private original = '';
    lines: Line[] = [];
    query = '';
    loading = true;
    saving = false;

    get canWrite(): boolean {
        return this.menuStore.hasPermission('role_permission', 'write');
    }

    get dirty(): boolean {
        return this.roleId !== null && this.snapshot() !== this.original;
    }

    ngOnInit(): void {
        this.fetch(null);
    }

    private url(): string {
        return `${environment.apiBaseUrl}/role-permissions`;
    }

    private fetch(roleId: number | null): void {
        this.loading = true;
        this.http.get<ApiResponse<Payload>>(this.url(), { params: roleId ? { roleId } : {} }).subscribe({
            next: (res) => {
                this.loading = false;
                if (!res.success || !res.data) return;
                this.data = res.data;
                this.roles = res.data.roles;
                this.buildLines();
                this.state.clear();
                const byMenu = new Map(res.data.access.map((a) => [a.menu_id, a]));
                for (const m of res.data.menus.filter((x) => !x.is_folder)) {
                    const a = byMenu.get(m.id);
                    this.state.set(m.id, { is_read: !!a?.is_read, is_write: !!a?.is_write, is_delete: !!a?.is_delete, is_print: !!a?.is_print });
                }
                this.original = this.snapshot();
            },
            error: (e) => {
                this.loading = false;
                this.message.add({ severity: 'error', summary: 'Error', detail: e?.status === 403 ? "You don't have permission to view this." : 'Failed to load.' });
            }
        });
    }

    onRole(): void {
        const go = () => this.fetch(this.roleId);
        if (this.dirty) {
            this.confirmation.confirm({ message: 'Discard the unsaved changes of the previous role?', header: 'Unsaved changes', icon: 'pi pi-exclamation-triangle', acceptLabel: 'Discard', rejectLabel: 'Stay', accept: go });
        } else go();
    }

    private snapshot(): string {
        return JSON.stringify([...this.state.entries()].sort((a, b) => a[0] - b[0]));
    }

    private buildLines(): void {
        const d = this.data!;
        const out: Line[] = [];
        for (const g of d.groups) {
            const inGroup = d.menus.filter((m) => m.group_id === g.id);
            if (!inGroup.length) continue;
            const ids = new Set(inGroup.map((m) => m.id));
            const parentOf = (m: MenuRow) => (m.parent_id && ids.has(m.parent_id) ? m.parent_id : 0);
            const screensUnder = (parent: number): number[] => inGroup.filter((m) => parentOf(m) === parent).flatMap((m) => (m.is_folder ? screensUnder(m.id) : [m.id]));
            out.push({ kind: 'group', depth: 0, id: g.id, name: g.name, hint: '', screens: inGroup.filter((m) => !m.is_folder).map((m) => m.id) });
            const walk = (parent: number, depth: number) => {
                const kids = inGroup.filter((m) => parentOf(m) === parent).sort((a, b) => a.serial_no - b.serial_no);
                for (const m of kids) {
                    if (m.is_folder) {
                        out.push({ kind: 'folder', depth, id: m.id, name: m.name, hint: '', screens: screensUnder(m.id) });
                        walk(m.id, depth + 1);
                    } else out.push({ kind: 'screen', depth, id: m.id, name: m.name, hint: m.is_menu ? m.route || '' : 'action inside a screen (no menu link)', screens: [m.id] });
                }
            };
            walk(0, 1);
        }
        this.lines = out;
    }

    get shown(): Line[] {
        const q = this.query.trim().toLowerCase();
        if (!q) return this.lines;
        const out: Line[] = [];
        let group: Line | null = null;
        for (const l of this.lines) {
            if (l.kind === 'group') {
                group = l;
                continue;
            }
            if (l.kind === 'screen' && (l.name.toLowerCase().includes(q) || l.hint.toLowerCase().includes(q))) {
                if (group && out[out.length - 1] !== group) out.push(group);
                out.push({ ...l, depth: 1 });
            }
        }
        return out;
    }

    /** checked / partly checked state of a line for one flag */
    checked(l: Line, f: Flag): boolean {
        return l.screens.length > 0 && l.screens.every((id) => this.state.get(id)?.[f]);
    }
    partial(l: Line, f: Flag): boolean {
        const n = l.screens.filter((id) => this.state.get(id)?.[f]).length;
        return n > 0 && n < l.screens.length;
    }

    toggle(l: Line, f: Flag, on: boolean): void {
        for (const id of l.screens) {
            const s = this.state.get(id);
            if (!s) continue;
            s[f] = on;
            // Add / edit, Delete and Print need See; removing See removes the rest
            if (on && f !== 'is_read') s.is_read = true;
            if (!on && f === 'is_read') s.is_write = s.is_delete = s.is_print = false;
        }
    }

    save(): void {
        if (!this.roleId) return;
        this.saving = true;
        const items = [...this.state.entries()].map(([menuId, s]) => ({ menuId, isRead: s.is_read, isWrite: s.is_write, isDelete: s.is_delete, isPrint: s.is_print }));
        this.http.put<ApiResponse<unknown>>(this.url(), { roleId: this.roleId, items }).subscribe({
            next: (res) => {
                this.saving = false;
                if (res.success) {
                    this.original = this.snapshot();
                    this.message.add({ severity: 'success', summary: 'Saved', detail: 'People with this role get the new access the next time they sign in.' });
                } else this.message.add({ severity: 'error', summary: 'Not saved', detail: res.message ?? 'Please try again.' });
            },
            error: (e) => {
                this.saving = false;
                this.message.add({ severity: 'error', summary: 'Error', detail: e?.status === 403 ? "You don't have permission to do this." : 'Save failed.' });
            }
        });
    }
}
