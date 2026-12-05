import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { CommissionRuleService } from '../../services/commission-rule.service';
import { RoleLookupService } from '../../services/role-lookup.service';
import { CommissionMode, CommissionRule, CommissionScope, MODE_OPTIONS, PARTICIPANT_TYPE_OPTIONS, PURPOSE_OPTIONS_WITH_ALL, Role, SCOPE_OPTIONS } from '../../models/commission.model';
import { MasterDataStore } from '@/store/master/master-data.store';
import { UsersStore } from '@/store/user/users.store';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-commission-rule-list',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DialogModule, InputNumberModule, TextareaModule, SelectModule, TableModule, TagModule, ToastModule, ToggleSwitchModule, ConfirmDialogModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './commission-rule-list.html'
})
export class CommissionRuleList implements OnInit {
    private fb = inject(FormBuilder);
    private ruleService = inject(CommissionRuleService);
    private roleLookupService = inject(RoleLookupService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    masterDataStore = inject(MasterDataStore);
    usersStore = inject(UsersStore);
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    participantTypeOptions = PARTICIPANT_TYPE_OPTIONS;
    scopeOptions = SCOPE_OPTIONS;
    modeOptions = MODE_OPTIONS;
    purposeOptionsWithAll = PURPOSE_OPTIONS_WITH_ALL;
    /** Self-generated-lead bonus % only makes sense for the two roles that can personally close a sale from their own lead. */
    selfGeneratedBonusApplicable = (participantType: string) => participantType === 'SalePerson' || participantType === 'ProductPerson';

    roles = signal<Role[]>([]);
    roleOptions = computed(() => this.roles().map((r) => ({ label: r.name, value: r.id })));
    departmentOptions = computed(() => this.masterDataStore.items.departments().map((d: any) => ({ label: d.name, value: d.id })));
    userOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false)
            .map((u) => ({ label: u.user.name + (u.user.employeeId ? ` (${u.user.employeeId})` : ''), value: u.user.id }))
    );

    items = signal<CommissionRule[]>([]);
    loading = signal(false);

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;

    form: FormGroup = this.fb.group({
        participant_type: ['SalePerson', Validators.required],
        scope: ['role_department' as CommissionScope, Validators.required],
        role_id: [null],
        department_id: [null],
        user_id: [null],
        purpose: [null as number | null],
        mode: ['Percentage' as CommissionMode, Validators.required],
        percentage: [null as number | null],
        fixed_amount: [null as number | null],
        self_generated_bonus_percentage: [null as number | null],
        description: ['']
    });

    ngOnInit() {
        this.usersStore.load();
        this.roleLookupService.getAll().subscribe({
            next: (res) => {
                if (res.success) this.roles.set(res.data || []);
            }
        });
        this.load();
    }

    load() {
        this.loading.set(true);
        this.ruleService.getAll().subscribe({
            next: (res) => {
                this.loading.set(false);
                if (res.success) this.items.set(res.data || []);
            },
            error: () => this.loading.set(false)
        });
    }

    private scopeOf(rule: CommissionRule): CommissionScope {
        if (rule.user_id) return 'individual';
        if (rule.role_id && rule.department_id) return 'role_department';
        if (rule.role_id) return 'role_only';
        return 'department_only';
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.form.reset({ participant_type: 'SalePerson', scope: 'role_department', purpose: null, mode: 'Percentage', percentage: null, fixed_amount: null, self_generated_bonus_percentage: null });
        this.itemDialog = true;
    }

    editItem(item: CommissionRule) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset({
            participant_type: item.participant_type,
            scope: this.scopeOf(item),
            role_id: item.role_id,
            department_id: item.department_id,
            user_id: item.user_id,
            purpose: item.purpose ?? null,
            mode: item.mode || 'Percentage',
            percentage: item.percentage,
            fixed_amount: item.fixed_amount,
            self_generated_bonus_percentage: item.self_generated_bonus_percentage,
            description: item.description
        });
        this.itemDialog = true;
    }

    hideDialog() {
        this.itemDialog = false;
        this.form.reset();
    }

    saveItem() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        const value = this.form.getRawValue();
        const scope: CommissionScope = value.scope;
        const mode: CommissionMode = value.mode;
        const payload = {
            participant_type: value.participant_type,
            purpose: value.purpose,
            mode,
            percentage: mode === 'Percentage' ? value.percentage : null,
            fixed_amount: mode === 'FixedAmount' ? value.fixed_amount : null,
            self_generated_bonus_percentage: mode === 'Percentage' && this.selfGeneratedBonusApplicable(value.participant_type) ? value.self_generated_bonus_percentage : null,
            description: value.description,
            role_id: scope === 'role_department' || scope === 'role_only' ? value.role_id : null,
            department_id: scope === 'role_department' || scope === 'department_only' ? value.department_id : null,
            user_id: scope === 'individual' ? value.user_id : null
        };

        if ((scope === 'role_department' && (!payload.role_id || !payload.department_id)) || (scope === 'role_only' && !payload.role_id) || (scope === 'department_only' && !payload.department_id) || (scope === 'individual' && !payload.user_id)) {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Please complete the selected scope.' });
            return;
        }

        if (mode === 'Percentage' && (payload.percentage == null || payload.percentage < 0 || payload.percentage > 100)) {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Please enter a percentage between 0 and 100.' });
            return;
        }

        if (mode === 'FixedAmount' && (payload.fixed_amount == null || payload.fixed_amount < 0)) {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Please enter a fixed amount.' });
            return;
        }

        const request$ = this.isEditMode && this.currentEditId ? this.ruleService.update({ ...payload, id: this.currentEditId }) : this.ruleService.add(payload);

        request$.subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Commission rule ${this.isEditMode ? 'updated' : 'added'} successfully` });
                    this.hideDialog();
                    this.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                }
            },
            error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' })
        });
    }

    toggleActive(item: CommissionRule) {
        this.ruleService.toggleActive(item.id).subscribe({
            next: (res) => {
                if (res.success) this.load();
                else this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Update failed' });
            }
        });
    }

    deleteItem(item: CommissionRule) {
        this.confirmationService.confirm({
            message: `Delete this commission rule?`,
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.ruleService.delete(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Commission rule deleted' });
                            this.load();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed' });
                        }
                    },
                    error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Delete failed' })
                });
            }
        });
    }

    participantLabel(type: string): string {
        return this.participantTypeOptions.find((o) => o.value === type)?.label || type;
    }

    purposeLabel(purpose: number | null | undefined): string {
        return this.purposeOptionsWithAll.find((o) => o.value === (purpose ?? null))?.label || 'All Purposes';
    }

    scopeLabel(rule: CommissionRule): string {
        const scope = this.scopeOf(rule);
        if (scope === 'individual') return `Individual: ${rule.user?.name || rule.user_id}`;
        if (scope === 'role_department') return `${rule.role?.name || rule.role_id} + ${rule.department?.name || rule.department_id}`;
        if (scope === 'role_only') return `Role: ${rule.role?.name || rule.role_id}`;
        return `Department: ${rule.department?.name || rule.department_id}`;
    }
}
