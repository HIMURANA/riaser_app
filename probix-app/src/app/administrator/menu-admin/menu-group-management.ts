import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';

import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuAdminService, MenuGroupRow, SaveResult } from './menu-admin.service';

interface GroupForm {
    id: number | null;
    name: string;
    icon: string;
    contentKey: string;
    serialNo: number | null;
}

const EMPTY: GroupForm = { id: null, name: '', icon: 'pi pi-folder', contentKey: '', serialNo: null };

/** Menu groups: the headings of the sidebar and of the Role Permission screen. */
@Component({
    selector: 'app-menu-group-management',
    imports: [FormsModule, ButtonModule, ConfirmDialogModule, DialogModule, InputNumberModule, InputTextModule, TableModule, ToastModule],
    providers: [MessageService, ConfirmationService],
    template: `
        <p-toast />
        <p-confirmdialog />
        <div class="card">
            <div class="mb-4 flex flex-wrap items-start justify-between gap-3">
                <div>
                    <h2 class="m-0 text-2xl font-semibold">Menu groups</h2>
                    <p class="mb-0 mt-1 text-muted-color">Groups are the headings of the sidebar. A group without visible menus is hidden. Its content key cannot change after it is created.</p>
                </div>
                @if (canWrite()) {
                    <p-button label="New group" icon="pi pi-plus" (onClick)="open(null)" />
                }
            </div>

            <p-table [value]="groups()" [loading]="loading()" dataKey="id" styleClass="p-datatable-sm">
                <ng-template #header>
                    <tr>
                        <th class="w-20">Order</th>
                        <th>Group</th>
                        <th>Content key</th>
                        <th class="w-24">Menus</th>
                        <th class="w-32 text-right">Actions</th>
                    </tr>
                </ng-template>
                <ng-template #body let-g>
                    <tr>
                        <td>{{ g.serial_no }}</td>
                        <td>
                            <i [class]="g.icon" class="mr-2"></i><span class="font-medium">{{ g.name }}</span>
                        </td>
                        <td><code>{{ g.content_key }}</code></td>
                        <td>{{ g.menu_count }}</td>
                        <td class="text-right">
                            @if (canWrite()) {
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" (onClick)="open(g)" ariaLabel="Edit group" />
                            }
                            @if (canDelete()) {
                                <p-button icon="pi pi-trash" [text]="true" [rounded]="true" severity="danger" [disabled]="g.menu_count > 0" (onClick)="remove(g)" ariaLabel="Delete group" />
                            }
                        </td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <p-dialog [visible]="dialogOpen()" (visibleChange)="dialogOpen.set($event)" [modal]="true" [style]="{ width: '30rem' }" [header]="form().id ? 'Edit group' : 'New group'">
            <div class="flex flex-col gap-4">
                <div class="flex flex-col gap-2">
                    <label for="g-name" class="font-medium">Name</label>
                    <input id="g-name" pInputText [ngModel]="form().name" (ngModelChange)="patch({ name: $event })" maxlength="100" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="g-key" class="font-medium">Content key</label>
                    <input id="g-key" pInputText [ngModel]="form().contentKey" (ngModelChange)="patch({ contentKey: $event })" [disabled]="!!form().id" placeholder="e.g. rent_desk" />
                    <small class="text-muted-color">Lower-case letters, digits and _. Fixed once created.</small>
                </div>
                <div class="flex flex-col gap-2">
                    <label for="g-icon" class="font-medium">Icon</label>
                    <input id="g-icon" pInputText [ngModel]="form().icon" (ngModelChange)="patch({ icon: $event })" placeholder="pi pi-folder" />
                </div>
                <div class="flex flex-col gap-2">
                    <label for="g-order" class="font-medium">Order</label>
                    <p-inputnumber inputId="g-order" [ngModel]="form().serialNo" (ngModelChange)="patch({ serialNo: $event })" [min]="0" placeholder="Last" />
                </div>
            </div>
            <ng-template #footer>
                <p-button label="Cancel" [text]="true" (onClick)="dialogOpen.set(false)" />
                <p-button label="Save" icon="pi pi-check" [loading]="saving()" [disabled]="!form().name.trim() || !form().contentKey.trim()" (onClick)="save()" />
            </ng-template>
        </p-dialog>
    `
})
export class MenuGroupManagement implements OnInit {
    private readonly service = inject(MenuAdminService);
    private readonly message = inject(MessageService);
    private readonly confirmation = inject(ConfirmationService);
    private readonly menuStore = inject(MenuStore);

    readonly groups = signal<MenuGroupRow[]>([]);
    readonly loading = signal(false);
    readonly saving = signal(false);
    readonly dialogOpen = signal(false);
    readonly form = signal<GroupForm>({ ...EMPTY });

    readonly canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.MenuGroupManagement, PermissionEnum.Write));
    readonly canDelete = computed(() => this.menuStore.hasPermission(ContentKeyEnum.MenuGroupManagement, PermissionEnum.Delete));

    ngOnInit(): void {
        this.load();
    }

    patch(change: Partial<GroupForm>): void {
        this.form.update((f) => ({ ...f, ...change }));
    }

    open(g: MenuGroupRow | null): void {
        this.form.set(g ? { id: g.id, name: g.name ?? '', icon: g.icon ?? '', contentKey: g.content_key ?? '', serialNo: g.serial_no } : { ...EMPTY });
        this.dialogOpen.set(true);
    }

    save(): void {
        const f = this.form();
        this.saving.set(true);
        this.service
            .saveGroup({
                id: f.id,
                name: f.name.trim(),
                icon: f.icon.trim(),
                content_key: f.contentKey.trim().toLowerCase(),
                serial_no: f.serialNo ?? undefined
            })
            .subscribe({
                next: (res) => this.done(res, 'Group saved.'),
                error: (err: { error?: { message?: string } }) => this.failed(err)
            });
    }

    remove(g: MenuGroupRow): void {
        this.confirmation.confirm({
            header: 'Delete group',
            message: `Delete the group "${g.name}"?`,
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () =>
                this.service.deleteGroup(g.id).subscribe({
                    next: (res) => this.done(res, 'Group deleted.'),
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
        this.service.groups().subscribe({
            next: (res) => {
                this.groups.set(res.success ? (res.data ?? []) : []);
                this.loading.set(false);
            },
            error: () => {
                this.loading.set(false);
                this.message.add({ severity: 'error', summary: 'Error', detail: 'Menu groups could not be loaded.' });
            }
        });
    }
}
