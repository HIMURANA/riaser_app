import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';

import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuAdminService, MenuGroupRow, MenuRow, SaveResult } from './menu-admin.service';

interface MenuForm {
    id: number | null;
    name: string;
    icon: string;
    contentKey: string;
    route: string;
    groupId: number | null;
    parentId: number;
    serialNo: number | null;
    isMenu: boolean;
}

const EMPTY: MenuForm = { id: null, name: '', icon: 'pi pi-circle', contentKey: '', route: '', groupId: null, parentId: 0, serialNo: null, isMenu: true };

/**
 * Menus: sidebar entries and permission-only keys. A new menu is created with every role switched off; grant it in Role Permission.
 * Keys the application checks in code (screens with special rules, Access Rules, workflow steps) can be renamed and moved but not deleted.
 */
@Component({
    selector: 'app-menu-management',
    imports: [FormsModule, ButtonModule, CheckboxModule, ConfirmDialogModule, DialogModule, IconFieldModule, InputIconModule, InputNumberModule, InputTextModule, SelectModule, TableModule, TagModule, ToastModule],
    providers: [MessageService, ConfirmationService],
    template: `
        <p-toast />
        <p-confirmdialog />
        <div class="card">
            <div class="mb-4 flex flex-wrap items-start justify-between gap-3">
                <div>
                    <h2 class="m-0 text-2xl font-semibold">Menus</h2>
                    <p class="mb-0 mt-1 text-muted-color">
                        Each menu has a content key that permissions refer to. A new menu starts hidden for every role: grant it in <b>Role Permission</b>. Untick <b>Show in sidebar</b> for a rule without a screen (it then appears under its group in
                        Role Permission only). A folder (key starting with <code>folder_</code>) groups menus in the sidebar.
                    </p>
                </div>
                @if (canWrite()) {
                    <p-button label="New menu" icon="pi pi-plus" (onClick)="open(null)" />
                }
            </div>

            <div class="mb-3 flex flex-wrap gap-3">
                <p-iconfield class="w-full sm:w-80">
                    <p-inputicon styleClass="pi pi-search" />
                    <input pInputText type="text" class="w-full" [ngModel]="query()" (ngModelChange)="query.set($event)" placeholder="Find a menu or key..." />
                </p-iconfield>
                <p-select class="w-full sm:w-64" [options]="groups()" optionLabel="name" optionValue="id" [ngModel]="groupFilter()" (ngModelChange)="groupFilter.set($event)" [showClear]="true" placeholder="All groups" appendTo="body" />
            </div>

            <p-table [value]="filtered()" [loading]="loading()" [rows]="25" [paginator]="filtered().length > 25" dataKey="id" styleClass="p-datatable-sm">
                <ng-template #header>
                    <tr>
                        <th>Menu</th>
                        <th>Content key</th>
                        <th>Route</th>
                        <th>Group</th>
                        <th class="w-20">Order</th>
                        <th class="w-24">Roles</th>
                        <th class="w-32 text-right">Actions</th>
                    </tr>
                </ng-template>
                <ng-template #body let-m>
                    <tr>
                        <td>
                            <i [class]="m.icon" class="mr-2"></i><span class="font-medium">{{ m.name }}</span>
                            @if (m.is_folder) {
                                <p-tag value="Folder" severity="secondary" class="ml-2" />
                            } @else if (!m.is_menu) {
                                <p-tag value="Rule" severity="info" class="ml-2" />
                            }
                        </td>
                        <td><code>{{ m.content_key }}</code></td>
                        <td class="text-muted-color">{{ m.route || '-' }}</td>
                        <td>{{ m.group_name }}</td>
                        <td>{{ m.serial_no }}</td>
                        <td>{{ m.granted_roles }}</td>
                        <td class="text-right">
                            @if (canWrite()) {
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" (onClick)="open(m)" ariaLabel="Edit menu" />
                            }
                            @if (canDelete()) {
                                <p-button icon="pi pi-trash" [text]="true" [rounded]="true" severity="danger" [disabled]="m.used_by_code" (onClick)="remove(m)" ariaLabel="Delete menu" />
                            }
                        </td>
                    </tr>
                </ng-template>
                <ng-template #emptymessage>
                    <tr>
                        <td colspan="7" class="text-muted-color">No menus found.</td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <p-dialog [visible]="dialogOpen()" (visibleChange)="dialogOpen.set($event)" [modal]="true" [style]="{ width: '34rem' }" [header]="form().id ? 'Edit menu' : 'New menu'">
            <div class="flex flex-col gap-4">
                <div class="flex flex-col gap-2">
                    <label for="m-name" class="font-medium">Name</label>
                    <input id="m-name" pInputText [ngModel]="form().name" (ngModelChange)="patch({ name: $event })" maxlength="150" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="m-key" class="font-medium">Content key</label>
                    <input id="m-key" pInputText [ngModel]="form().contentKey" (ngModelChange)="patch({ contentKey: $event })" [disabled]="!!form().id" placeholder="e.g. rent_leads" />
                    <small class="text-muted-color">Lower-case letters, digits and _. Fixed once created.</small>
                </div>
                <div class="flex flex-col gap-2">
                    <label for="m-group" class="font-medium">Group</label>
                    <p-select inputId="m-group" [options]="groups()" optionLabel="name" optionValue="id" [ngModel]="form().groupId" (ngModelChange)="patch({ groupId: $event, parentId: 0 })" placeholder="Choose a group" appendTo="body" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="m-parent" class="font-medium">Folder</label>
                    <p-select inputId="m-parent" [options]="folderOptions()" optionLabel="name" optionValue="id" [ngModel]="form().parentId" (ngModelChange)="patch({ parentId: $event ?? 0 })" appendTo="body" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="m-route" class="font-medium">Route</label>
                    <input id="m-route" pInputText [ngModel]="form().route" (ngModelChange)="patch({ route: $event })" placeholder="e.g. leads (empty for a folder or a rule)" />
                    <small class="text-muted-color">The page must exist in the app. The route guard opens it only for roles that can see this menu.</small>
                </div>
                <div class="grid grid-cols-2 gap-4">
                    <div class="flex flex-col gap-2">
                        <label for="m-icon" class="font-medium">Icon</label>
                        <input id="m-icon" pInputText [ngModel]="form().icon" (ngModelChange)="patch({ icon: $event })" placeholder="pi pi-circle" />
                    </div>
                    <div class="flex flex-col gap-2">
                        <label for="m-order" class="font-medium">Order</label>
                        <p-inputnumber inputId="m-order" [ngModel]="form().serialNo" (ngModelChange)="patch({ serialNo: $event })" [min]="0" placeholder="Last" />
                    </div>
                </div>
                <div class="flex items-center gap-2">
                    <p-checkbox inputId="m-ismenu" [binary]="true" [ngModel]="form().isMenu" (ngModelChange)="patch({ isMenu: $event })" />
                    <label for="m-ismenu">Show in sidebar</label>
                </div>
            </div>
            <ng-template #footer>
                <p-button label="Cancel" [text]="true" (onClick)="dialogOpen.set(false)" />
                <p-button label="Save" icon="pi pi-check" [loading]="saving()" [disabled]="!form().name.trim() || !form().contentKey.trim() || !form().groupId" (onClick)="save()" />
            </ng-template>
        </p-dialog>
    `
})
export class MenuManagement implements OnInit {
    private readonly service = inject(MenuAdminService);
    private readonly message = inject(MessageService);
    private readonly confirmation = inject(ConfirmationService);
    private readonly menuStore = inject(MenuStore);

    readonly menus = signal<MenuRow[]>([]);
    readonly groups = signal<MenuGroupRow[]>([]);
    readonly loading = signal(false);
    readonly saving = signal(false);
    readonly dialogOpen = signal(false);
    readonly query = signal('');
    readonly groupFilter = signal<number | null>(null);
    readonly form = signal<MenuForm>({ ...EMPTY });

    readonly canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.MenuManagement, PermissionEnum.Write));
    readonly canDelete = computed(() => this.menuStore.hasPermission(ContentKeyEnum.MenuManagement, PermissionEnum.Delete));

    readonly filtered = computed(() => {
        const q = this.query().trim().toLowerCase();
        const g = this.groupFilter();
        return this.menus().filter((m) => (g == null || m.group_id === g) && (!q || (m.name ?? '').toLowerCase().includes(q) || (m.content_key ?? '').includes(q) || (m.route ?? '').toLowerCase().includes(q)));
    });

    /** "No folder" plus the folders of the chosen group (never the menu itself). */
    readonly folderOptions = computed(() => {
        const f = this.form();
        const folders = this.menus()
            .filter((m) => m.is_folder && m.group_id === f.groupId && m.id !== f.id)
            .map((m) => ({ id: m.id, name: m.name ?? m.content_key ?? '' }));
        return [{ id: 0, name: 'No folder (top level)' }, ...folders];
    });

    ngOnInit(): void {
        this.load();
    }

    patch(change: Partial<MenuForm>): void {
        this.form.update((f) => ({ ...f, ...change }));
    }

    open(m: MenuRow | null): void {
        this.form.set(
            m
                ? { id: m.id, name: m.name ?? '', icon: m.icon ?? '', contentKey: m.content_key ?? '', route: m.route ?? '', groupId: m.group_id, parentId: m.parent_id, serialNo: m.serial_no, isMenu: m.is_menu }
                : { ...EMPTY, groupId: this.groupFilter() }
        );
        this.dialogOpen.set(true);
    }

    save(): void {
        const f = this.form();
        if (f.groupId == null) return;
        this.saving.set(true);
        this.service
            .saveMenu({
                id: f.id,
                name: f.name.trim(),
                icon: f.icon.trim(),
                content_key: f.contentKey.trim().toLowerCase(),
                route: f.route.trim(),
                group_id: f.groupId,
                parent_id: f.parentId,
                serial_no: f.serialNo ?? undefined,
                is_menu: f.isMenu
            })
            .subscribe({
                next: (res) => this.done(res, f.id ? 'Menu saved.' : 'Menu created. Grant it to roles in Role Permission.'),
                error: (err: { error?: { message?: string } }) => this.failed(err)
            });
    }

    remove(m: MenuRow): void {
        this.confirmation.confirm({
            header: 'Delete menu',
            message: `Delete "${m.name}" and its permission rows for every role?`,
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () =>
                this.service.deleteMenu(m.id).subscribe({
                    next: (res) => this.done(res, 'Menu deleted.'),
                    error: (err: { error?: { message?: string } }) => this.failed(err)
                })
        });
    }

    private done(res: SaveResult, ok: string): void {
        this.saving.set(false);
        if (!res.success) {
            this.message.add({ severity: 'warn', summary: 'Not saved', detail: res.message ?? 'The change was not saved.' });
            return;
        }
        this.message.add({ severity: 'success', summary: 'Done', detail: ok });
        this.dialogOpen.set(false);
        this.load();
    }

    private failed(err: { error?: { message?: string } }): void {
        this.saving.set(false);
        this.message.add({ severity: 'error', summary: 'Error', detail: err.error?.message ?? 'The change was not saved.' });
    }

    private load(): void {
        this.loading.set(true);
        this.service.groups().subscribe({ next: (res) => this.groups.set(res.success ? (res.data ?? []) : []) });
        this.service.menus().subscribe({
            next: (res) => {
                this.menus.set(res.success ? (res.data ?? []) : []);
                this.loading.set(false);
            },
            error: () => {
                this.loading.set(false);
                this.message.add({ severity: 'error', summary: 'Error', detail: 'Menus could not be loaded.' });
            }
        });
    }
}
