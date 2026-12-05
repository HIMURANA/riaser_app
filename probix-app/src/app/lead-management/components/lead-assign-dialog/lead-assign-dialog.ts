import { MenuStore } from '@/store/user/menu.store';
import { AccessKeyEnum } from '@/core/models/permission.model';
import { LeadService } from '@/lead-management/services/lead.service';
import { DepartmentEnum } from '@/shared/constants/util.constant';
import { MasterDataStore } from '@/store/master/master-data.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';

export type LeadHandOverMode = 'assign' | 'reassign' | 'transfer';

const COPY: Record<LeadHandOverMode, { title: string; verb: string; icon: string; help: string; done: string }> = {
    assign: { title: 'Assign to a sales person', verb: 'Assign', icon: 'pi pi-user-plus', help: 'The sales person is told right away and gets the follow-up deadline from the settings.', done: 'assigned' },
    reassign: { title: 'Reassign the lead', verb: 'Reassign', icon: 'pi pi-refresh', help: 'The seller missed the first follow-up. Give the lead to someone (or the same person again) and a new follow-up deadline starts.', done: 'reassigned' },
    transfer: { title: 'Transfer to another sales person', verb: 'Transfer', icon: 'pi pi-arrow-right-arrow-left', help: 'The new person takes over and a new follow-up deadline starts. The previous seller keeps a view-only copy in their to-do list.', done: 'transferred' }
};

/**
 * One dialog for the three ways a lead changes hands: assign (nobody has it yet), transfer (move it to another seller) and
 * reassign (the seller missed their follow-up, so start over). Used by the lead list, the to-do list and the SLA report.
 */
@Component({
    selector: 'app-lead-assign-dialog',
    imports: [CommonModule, FormsModule, DialogModule, ButtonModule, SelectModule, TextareaModule],
    template: `
        <p-dialog [visible]="visible()" (visibleChange)="visible.set($event)" [modal]="true" [draggable]="false" [resizable]="false" [dismissableMask]="true" [style]="{ width: '30rem', 'max-width': '96vw' }" [header]="copy().title">
            <div class="flex flex-col gap-4 pt-1">
                <div class="flex items-start gap-3 p-3 rounded-lg bg-surface-50 dark:bg-surface-800">
                    <i [class]="copy().icon" class="text-xl text-primary mt-0.5"></i>
                    <div class="text-sm">
                        <div class="font-semibold mb-1">{{ leadIds().length === 1 ? 'Lead #' + leadIds()[0] : leadIds().length + ' leads selected' }}</div>
                        <div class="text-muted-color">{{ copy().help }}</div>
                    </div>
                </div>

                @if (branchOptions().length > 1) {
                <div>
                    <label class="block mb-1 text-sm font-semibold">Branch</label>
                    <p-select fluid [options]="branchOptions()" optionLabel="label" optionValue="value" [ngModel]="branchId()" (ngModelChange)="branchId.set($event); sellerId = null" appendTo="body" placeholder="Branch" />
                </div>
                }

                <div>
                    <label class="block mb-1 text-sm font-semibold">Sales person <span class="text-red-500">*</span></label>
                    <p-select fluid [options]="sellerOptions()" optionLabel="label" optionValue="value" [(ngModel)]="sellerId" [filter]="true" filterPlaceholder="Search name" appendTo="body" placeholder="Choose who gets the lead" emptyMessage="No sales person in this branch" [invalid]="submitted && !sellerId" />
                </div>

                <div>
                    <label class="block mb-1 text-sm font-semibold">Note <span class="text-muted-color font-normal">(optional)</span></label>
                    <textarea pTextarea rows="2" class="w-full" [(ngModel)]="remarks" placeholder="Why, or what the seller should know"></textarea>
                </div>
            </div>

            <ng-template #footer>
                <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="visible.set(false)" />
                <p-button [label]="copy().verb" [icon]="copy().icon" [loading]="busy()" (onClick)="submit()" />
            </ng-template>
        </p-dialog>
    `
})
export class LeadAssignDialog {
    private readonly menuStore = inject(MenuStore);
    private leadService = inject(LeadService);
    private messageService = inject(MessageService);
    private usersStore = inject(UsersStore);
    private userRoleStore = inject(UserRoleStore);
    private master = inject(MasterDataStore);

    visible = model(false);
    mode = input<LeadHandOverMode>('assign');
    leadIds = input<number[]>([]);
    /** Emitted after the change went through, so the page can reload. */
    done = output<void>();

    copy = computed(() => COPY[this.mode()]);
    branchId = signal<number | null>(null);
    sellerId: number | null = null;
    remarks = '';
    submitted = false;
    busy = signal(false);

    branchOptions = computed(() => this.master.items().branches.map((b) => ({ label: b.name ?? `Branch ${b.id}`, value: b.id })));

    sellerOptions = computed(() => {
        const branch = this.branchId();
        return this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor) && (branch == null || r.branchId == branch)))
            .map((u) => ({ label: u.user.name, value: u.user.id }));
    });

    constructor() {
        this.usersStore.load();
        this.userRoleStore.load();
        // Every time the dialog opens: start clean, in the caller's own branch.
        effect(
            () => {
                if (!this.visible()) return;
                this.sellerId = null;
                this.remarks = '';
                this.submitted = false;
                this.branchId.set(this.userRoleStore.roles()?.[0]?.branchId ?? null);
            },
            { allowSignalWrites: true }
        );
    }

    submit() {
        this.submitted = true;
        if (!this.sellerId || !this.leadIds().length) return;
        const body = { leadIds: this.leadIds(), assign_to: this.sellerId, remarks: this.remarks.trim() || undefined };
        const call = this.mode() === 'transfer' ? this.leadService.transfer(body) : this.leadService.assign(body);

        this.busy.set(true);
        call.subscribe({
            next: (res: any) => {
                this.busy.set(false);
                if (res?.success === false) {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'The action failed.' });
                    return;
                }
                const n = this.leadIds().length;
                this.messageService.add({ severity: 'success', summary: this.copy().verb, detail: `${n} lead${n > 1 ? 's' : ''} ${this.copy().done}.` });
                this.visible.set(false);
                this.done.emit();
            },
            error: (err) => {
                this.busy.set(false);
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'Something went wrong.' });
            }
        });
    }
}
