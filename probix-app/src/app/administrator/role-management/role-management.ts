import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';

import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import { MasterDataStore } from '@/store/master/master-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

interface RoleRow {
    id: number;
    name: string | null;
    accessLevel: number;
    departmentId: number | null;
}

interface RoleForm {
    id: number | null;
    name: string;
    departmentId: number | null;
    accessLevel: number;
    copyFromRoleId: number | null;
}

interface SaveResult {
    success: boolean;
    message?: string;
}

const EMPTY_FORM: RoleForm = { id: null, name: '', departmentId: null, accessLevel: 1, copyFromRoleId: null };

/**
 * Role management: create, rename, copy and delete roles. What a role may do (screens, business lines, steps, teams) is set in
 * Role Permission. "Copy permissions from" starts a new role with exactly the access of an existing one, e.g. a Rental Advisor
 * copied from Sales Advisor, then limited to the Rent business line.
 */
@Component({
    selector: 'app-role-management',
    imports: [FormsModule, ButtonModule, ConfirmDialogModule, DialogModule, IconFieldModule, InputIconModule, InputNumberModule, InputTextModule, SelectModule, TableModule, ToastModule, TooltipModule],
    providers: [MessageService, ConfirmationService],
    template: `
        <p-toast />
        <p-confirmdialog />
        <div class="card">
            <div class="mb-4 flex flex-wrap items-start justify-between gap-3">
                <div>
                    <h2 class="m-0 text-2xl font-semibold">Roles</h2>
                    <p class="mb-0 mt-1 text-muted-color">
                        Create a role here, then set what it can do in <b>Role Permission</b> (screens, business lines Sale / Rent / Land, lead and product steps, teams). Department and level are labels for lists and reports; they do not
                        grant access.
                    </p>
                </div>
                @if (canWrite()) {
                    <p-button label="New role" icon="pi pi-plus" (onClick)="openNew()" />
                }
            </div>

            <p-iconfield class="mb-3 block w-full sm:w-80">
                <p-inputicon styleClass="pi pi-search" />
                <input pInputText type="text" class="w-full" [ngModel]="query()" (ngModelChange)="query.set($event)" placeholder="Find a role..." />
            </p-iconfield>

            <p-table [value]="filtered()" [loading]="loading()" [rows]="20" [paginator]="filtered().length > 20" dataKey="id" styleClass="p-datatable-sm">
                <ng-template #header>
                    <tr>
                        <th>Role</th>
                        <th>Department</th>
                        <th class="w-28">Level</th>
                        <th class="w-48 text-right">Actions</th>
                    </tr>
                </ng-template>
                <ng-template #body let-role>
                    <tr>
                        <td class="font-medium">{{ role.name }}</td>
                        <td>{{ departmentName(role.departmentId) }}</td>
                        <td>{{ role.accessLevel }}</td>
                        <td class="text-right">
                            @if (canSeePermissions()) {
                                <p-button icon="pi pi-key" [text]="true" [rounded]="true" pTooltip="Permissions" (onClick)="openPermissions()" ariaLabel="Permissions" />
                            }
                            @if (canWrite()) {
                                <p-button icon="pi pi-copy" [text]="true" [rounded]="true" (onClick)="openCopy(role)" ariaLabel="Copy role" />
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" (onClick)="openEdit(role)" ariaLabel="Edit role" />
                            }
                            @if (canDelete()) {
                                <p-button icon="pi pi-trash" [text]="true" [rounded]="true" severity="danger" (onClick)="confirmDelete(role)" ariaLabel="Delete role" />
                            }
                        </td>
                    </tr>
                </ng-template>
                <ng-template #emptymessage>
                    <tr>
                        <td colspan="4" class="text-muted-color">No roles found.</td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <p-dialog [visible]="dialogOpen()" (visibleChange)="dialogOpen.set($event)" [modal]="true" [style]="{ width: '32rem' }" [header]="form().id ? 'Edit role' : 'New role'">
            <div class="flex flex-col gap-4">
                <div class="flex flex-col gap-2">
                    <label for="role-name" class="font-medium">Name</label>
                    <input id="role-name" pInputText [ngModel]="form().name" (ngModelChange)="patch({ name: $event })" maxlength="100" placeholder="e.g. Rental Advisor" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="role-dept" class="font-medium">Department</label>
                    <p-select inputId="role-dept" [options]="departments()" optionLabel="name" optionValue="id" [ngModel]="form().departmentId" (ngModelChange)="patch({ departmentId: $event })" [showClear]="true" placeholder="None" appendTo="body" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="role-level" class="font-medium">Level</label>
                    <p-inputnumber inputId="role-level" [ngModel]="form().accessLevel" (ngModelChange)="patch({ accessLevel: $event ?? 0 })" [min]="0" [max]="100" [showButtons]="true" />
                </div>
                @if (!form().id) {
                    <div class="flex flex-col gap-2">
                        <label for="role-copy" class="font-medium">Copy permissions from</label>
                        <p-select
                            inputId="role-copy"
                            [options]="roles()"
                            optionLabel="name"
                            optionValue="id"
                            [ngModel]="form().copyFromRoleId"
                            (ngModelChange)="patch({ copyFromRoleId: $event })"
                            [showClear]="true"
                            [filter]="true"
                            placeholder="Start with no access"
                            appendTo="body"
                        />
                        <small class="text-muted-color">Copies every screen, business line, step, team and data scope. Without a copy the role can do nothing until you grant it.</small>
                    </div>
                }
            </div>
            <ng-template #footer>
                <p-button label="Cancel" [text]="true" (onClick)="dialogOpen.set(false)" />
                <p-button label="Save" icon="pi pi-check" [loading]="saving()" [disabled]="!form().name.trim()" (onClick)="save()" />
            </ng-template>
        </p-dialog>
    `
})
export class RoleManagement implements OnInit {
    private readonly http = inject(HttpClient);
    private readonly message = inject(MessageService);
    private readonly confirmation = inject(ConfirmationService);
    private readonly router = inject(Router);
    private readonly masterData = inject(MasterDataStore);
    private readonly menuStore = inject(MenuStore);
    private readonly api = `${environment.apiBaseUrl}/Role`;

    readonly roles = signal<RoleRow[]>([]);
    readonly loading = signal(false);
    readonly saving = signal(false);
    readonly query = signal('');
    readonly dialogOpen = signal(false);
    readonly form = signal<RoleForm>({ ...EMPTY_FORM });

    readonly departments = computed(() => this.masterData.items().departments ?? []);
    readonly filtered = computed(() => {
        const q = this.query().trim().toLowerCase();
        const list = [...this.roles()].sort((a, b) => (a.name ?? '').localeCompare(b.name ?? ''));
        return q ? list.filter((r) => (r.name ?? '').toLowerCase().includes(q)) : list;
    });

    readonly canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.RoleManagement, PermissionEnum.Write));
    readonly canDelete = computed(() => this.menuStore.hasPermission(ContentKeyEnum.RoleManagement, PermissionEnum.Delete));
    readonly canSeePermissions = computed(() => this.menuStore.hasPermission(ContentKeyEnum.RolePermission, PermissionEnum.Read));

    ngOnInit(): void {
        this.load();
    }

    departmentName(id: number | null): string {
        return id == null ? '-' : (this.departments().find((d) => d.id === id)?.name ?? '-');
    }

    patch(change: Partial<RoleForm>): void {
        this.form.update((f) => ({ ...f, ...change }));
    }

    openNew(): void {
        this.form.set({ ...EMPTY_FORM });
        this.dialogOpen.set(true);
    }

    openCopy(role: RoleRow): void {
        this.form.set({ ...EMPTY_FORM, name: `${role.name ?? ''} (copy)`, departmentId: role.departmentId, accessLevel: role.accessLevel, copyFromRoleId: role.id });
        this.dialogOpen.set(true);
    }

    openEdit(role: RoleRow): void {
        this.form.set({ id: role.id, name: role.name ?? '', departmentId: role.departmentId, accessLevel: role.accessLevel, copyFromRoleId: null });
        this.dialogOpen.set(true);
    }

    openPermissions(): void {
        this.router.navigate(['/administrator/permission']);
    }

    save(): void {
        const f = this.form();
        const body = {
            id: f.id,
            name: f.name.trim(),
            department_id: f.departmentId,
            access_level: f.accessLevel,
            copy_from_role_id: f.id ? null : f.copyFromRoleId
        };
        this.saving.set(true);
        const request$ = f.id ? this.http.patch<SaveResult>(this.api, body) : this.http.put<SaveResult>(this.api, body);
        request$.subscribe({
            next: (res) => {
                this.saving.set(false);
                if (!res.success) {
                    this.message.add({ severity: 'warn', summary: 'Not saved', detail: res.message ?? 'The role could not be saved.' });
                    return;
                }
                this.message.add({ severity: 'success', summary: 'Saved', detail: f.id ? 'Role updated.' : 'Role created. Set its access in Role Permission.' });
                this.dialogOpen.set(false);
                this.menuStore.loadRolePools(true);
                this.load();
            },
            error: (err: { error?: { message?: string } }) => {
                this.saving.set(false);
                this.message.add({ severity: 'error', summary: 'Error', detail: err.error?.message ?? 'The role could not be saved.' });
            }
        });
    }

    confirmDelete(role: RoleRow): void {
        this.confirmation.confirm({
            header: 'Delete role',
            message: `Delete the role "${role.name}"? Roles still assigned to people cannot be deleted.`,
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () =>
                this.http.delete<SaveResult>(`${this.api}/${role.id}`).subscribe({
                    next: (res) => {
                        if (!res.success) {
                            this.message.add({ severity: 'warn', summary: 'Not deleted', detail: res.message ?? 'The role could not be deleted.' });
                            return;
                        }
                        this.message.add({ severity: 'success', summary: 'Deleted', detail: 'Role deleted.' });
                        this.load();
                    },
                    error: (err: { error?: { message?: string } }) => this.message.add({ severity: 'error', summary: 'Error', detail: err.error?.message ?? 'The role could not be deleted.' })
                })
        });
    }

    private load(): void {
        this.loading.set(true);
        this.http.get<ApiResponse<RoleRow[]>>(this.api).subscribe({
            next: (res) => {
                this.roles.set(res.success ? (res.data ?? []) : []);
                this.loading.set(false);
            },
            error: () => {
                this.roles.set([]);
                this.loading.set(false);
                this.message.add({ severity: 'error', summary: 'Error', detail: 'Roles could not be loaded.' });
            }
        });
    }
}
