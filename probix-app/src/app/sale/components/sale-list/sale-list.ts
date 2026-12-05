import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { MultiSelectModule } from 'primeng/multiselect';
import { DatePickerModule } from 'primeng/datepicker';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmationService, MessageService } from 'primeng/api';
import { SaleService } from '../../services/sale.service';
import { PARTICIPANT_LABELS, Sale, SaleCommissionEntry } from '../../models/sale.model';
import { MONTH_OPTIONS } from '@/payroll/models/payroll.model';
import { UserRoles } from '@/auth/auth.model';
import { UsersStore } from '@/store/user/users.store';
import { MenuStore } from '@/store/user/menu.store';
import { MasterDataStore } from '@/store/master/master-data.store';
import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-sale-list',
    standalone: true,
    imports: [CommonModule, FormsModule, ReactiveFormsModule, ButtonModule, DialogModule, InputNumberModule, InputTextModule, TextareaModule, SelectModule, MultiSelectModule, DatePickerModule, TableModule, TagModule, ToastModule, ConfirmDialogModule, TooltipModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './sale-list.html'
})
export class SaleList implements OnInit {
    private fb = inject(FormBuilder);
    private saleService = inject(SaleService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    usersStore = inject(UsersStore);
    menuStore = inject(MenuStore);
    masterDataStore = inject(MasterDataStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    monthOptions = MONTH_OPTIONS;

    /** Only "Sales" department members can be recorded as the Sale Person. */
    private salesDepartmentId = computed(() => this.masterDataStore.items.departments().find((d: any) => d.name?.toLowerCase() === 'sales')?.id ?? null);
    /** "Product Person" / "Data Collector" are both roles within the "Product" department. */
    private productDepartmentId = computed(() => this.masterDataStore.items.departments().find((d: any) => d.name?.toLowerCase() === 'product')?.id ?? null);
    /** "Marketing person" stipend recipients are Marketing-department members. */
    private marketingDepartmentId = computed(() => this.masterDataStore.items.departments().find((d: any) => d.name?.toLowerCase() === 'marketing')?.id ?? null);

    private activeUsers = computed(() => this.usersStore.users().filter((u) => u.user?.isActive !== false));

    private toOptions = (users: UserRoles[]) => users.map((u) => ({ label: u.user.name + (u.user.employeeId ? ` (${u.user.employeeId})` : ''), value: u.user.id }));

    userOptions = computed(() => this.toOptions(this.activeUsers()));

    salePersonOptions = computed(() => {
        const deptId = this.salesDepartmentId();
        return this.toOptions(this.activeUsers().filter((u) => deptId != null && u.roles.some((r) => r.role.departmentId === deptId)));
    });

    productPersonOptions = computed(() => {
        const deptId = this.productDepartmentId();
        return this.toOptions(this.activeUsers().filter((u) => deptId != null && u.roles.some((r) => r.role.departmentId === deptId && r.role.name?.toLowerCase() !== 'data collector')));
    });

    dataCollectorOptions = computed(() => this.toOptions(this.activeUsers().filter((u) => u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolDataCollector)))));

    /** Call Center stipend: members of the customer care pool (Role Permission > Access Rules). */
    callCenterPersonOptions = computed(() => this.toOptions(this.activeUsers().filter((u) => u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolCustomerCare)))));
    marketingPersonOptions = computed(() => {
        const deptId = this.marketingDepartmentId();
        return this.toOptions(this.activeUsers().filter((u) => deptId != null && u.roles.some((r) => r.role.departmentId === deptId)));
    });
    accountsPersonOptions = computed(() => this.toOptions(this.activeUsers().filter((u) => u.roles.some((r) => r.role.name?.toLowerCase() === 'accounts'))));
    hrPersonOptions = computed(() => this.toOptions(this.activeUsers().filter((u) => u.roles.some((r) => r.role.name?.toLowerCase() === 'hr executive'))));
    legalPersonOptions = computed(() => this.toOptions(this.activeUsers().filter((u) => u.roles.some((r) => r.role.name?.toLowerCase() === 'advocate'))));
    supportStaffPersonOptions = computed(() => this.toOptions(this.activeUsers().filter((u) => u.roles.some((r) => r.role.name?.toLowerCase() === 'support staff'))));
    managerOptions = computed(() => this.toOptions(this.activeUsers().filter((u) => u.roles.some((r) => r.role.name?.toLowerCase() === 'sales manager' || r.role.name?.toLowerCase() === 'product manager'))));

    branchOptions = computed(() => this.masterDataStore.items.branches().map((b: any) => ({ label: b.name, value: b.id })));

    productOptions = signal<{ label: string; value: number; dcId?: number }[]>([]);

    /** Area/Zone only — city is redundant on the product dropdown/table since branch already narrows the area. */
    private formatAddress(o: { houseNo?: string | null; road?: string | null; areaName?: string | null; zoneName?: string | null }): string {
        const parts = [o.houseNo ? `House ${o.houseNo}` : null, o.road ? `Road ${o.road}` : null, o.areaName, o.zoneName].filter(Boolean);
        return parts.length ? parts.join(', ') : '-';
    }

    private mouShortName(id?: number | null): string | null {
        if (id == null) return null;
        const unit = this.masterDataStore.items.measurementUnits().find((u: any) => u.id === id);
        return unit?.shortName || unit?.name || null;
    }

    private formatSize(o: { purpose?: number; size?: string | null; unitId?: number | null; landSize?: string | null }): string {
        if (o.purpose === 3) return o.landSize ? `${o.landSize} (Land)` : '-';
        return o.size ? `${o.size} ${this.mouShortName(o.unitId) || 'sqft'}` : '-';
    }

    /** Address (no city) for a linked product — used in the product dropdown. */
    productAddress(product?: Sale['product']): string {
        if (!product) return '-';
        return this.formatAddress({ houseNo: product.houseNo, road: product.road, areaName: product.area?.name, zoneName: product.zone?.name });
    }

    /** Area name shown as its own highlighted tag in the sale table/details view — kept out of productAddressDetail below so it isn't duplicated. */
    productAreaName(product?: Sale['product']): string | null {
        return product?.area?.name || null;
    }

    /** House/Road/Zone only, no Area — used alongside the highlighted Area tag in the sale table and details popup. */
    productAddressDetail(product?: Sale['product']): string {
        if (!product) return '-';
        const parts = [product.houseNo ? `House ${product.houseNo}` : null, product.road ? `Road ${product.road}` : null, product.zone?.name].filter(Boolean);
        return parts.length ? parts.join(', ') : '-';
    }

    productSize(product?: Sale['product']): string {
        if (!product) return '-';
        return this.formatSize({ purpose: product.purpose, size: product.size, unitId: product.measurementUnit?.id, landSize: product.landSize });
    }

    /** e.g. "July 2026" instead of "7/2026". */
    periodLabel(month?: number | null, year?: number | null): string {
        if (!month || !year) return '-';
        return `${MONTH_OPTIONS.find((m) => m.value === month)?.label || month} ${year}`;
    }

    /** Property type names are ambiguous alone (e.g. "Flat" exists as both a Residential and a Commercial type row)
     *  — same lookup the propertyTypeName/mouShortName pipes use, resolving both name and category together. */
    private resolvePropertyType(propertyTypeId?: number | null): { name: string; category: 'Residential' | 'Commercial' } | null {
        if (propertyTypeId == null) return null;
        const type = this.masterDataStore.items.propertyTypes().find((p: any) => p.id === propertyTypeId);
        if (!type) return null;
        return { name: type.name, category: type.propertyCategory === 2 ? 'Commercial' : 'Residential' };
    }

    /** e.g. "Residential Flat · Sale", "Commercial Office · Rent", or just "Residential Land" — Land has no Sale/Rent suffix. */
    saleTypeLabel(product?: Sale['product']): string {
        const type = this.resolvePropertyType(product?.propertyTypeId);
        const base = type ? `${type.category} ${type.name}` : 'Property';
        if (product?.purpose === 1) return `${base} · Sale`;
        if (product?.purpose === 2) return `${base} · Rent`;
        return base;
    }

    saleTypeSeverity(product?: Sale['product']): 'info' | 'secondary' {
        return this.resolvePropertyType(product?.propertyTypeId)?.category === 'Commercial' ? 'secondary' : 'info';
    }

    items = signal<Sale[]>([]);
    loading = signal(false);

    filterMonth: number | null = null;
    filterYear: number | null = null;
    filterBranch: number | null = null;

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;
    saving = false;

    viewDialog = false;
    viewSale: Sale | null = null;
    viewEntries: SaleCommissionEntry[] = [];

    form: FormGroup = this.fb.group({
        product_id: [null, Validators.required],
        month: [new Date().getMonth() + 1, Validators.required],
        year: [new Date().getFullYear(), Validators.required],
        sale_date: [new Date(), Validators.required],
        total_commission: [null, [Validators.required, Validators.min(0)]],
        branch_id: [null, Validators.required],
        sale_person_id: [null, Validators.required],
        product_person_id: [null],
        data_collector_id: [null],
        lead_source_person_id: [null],
        call_center_person_id: [null],
        marketing_person_ids: [[] as number[]],
        accounts_person_id: [null],
        hr_person_id: [null],
        legal_person_id: [null],
        support_staff_person_ids: [[] as number[]],
        manager_id: [null],
        note: [''],
        expenses: this.fb.array([]),
        individual_commissions: this.fb.array([])
    });

    get expenses(): FormArray {
        return this.form.get('expenses') as FormArray;
    }

    get individualCommissions(): FormArray {
        return this.form.get('individual_commissions') as FormArray;
    }

    ngOnInit() {
        this.usersStore.load();
        this.saleService.searchProducts().subscribe({
            next: (res) => {
                if (res.success) {
                    this.productOptions.set(
                        (res.data || []).map((p: any) => {
                            const address = this.formatAddress({ houseNo: p.houseNo, road: p.road, areaName: p.areaName, zoneName: p.zoneName });
                            const size = this.formatSize({ purpose: p.purpose, size: p.size, unitId: p.measurementUnitId, landSize: p.landSize });
                            return {
                                label: `${p.propertyId || '#' + p.id} — ${address} · ${size} · ${this.saleTypeLabel(p)}`,
                                value: p.id,
                                dcId: p.dcId
                            };
                        })
                    );
                }
            }
        });
        this.load();
    }

    load() {
        this.loading.set(true);
        this.saleService.getAll({ month: this.filterMonth ?? undefined, year: this.filterYear ?? undefined, branchId: this.filterBranch ?? undefined }).subscribe({
            next: (res) => {
                this.loading.set(false);
                if (res.success) this.items.set(res.data || []);
            },
            error: () => this.loading.set(false)
        });
    }

    private expenseGroup(label = '', amount: number | null = null): FormGroup {
        return this.fb.group({
            label: [label, Validators.required],
            amount: [amount, [Validators.required, Validators.min(0)]]
        });
    }

    private bonusGroup(userId: number | null = null, amount: number | null = null, note = ''): FormGroup {
        return this.fb.group({
            user_id: [userId, Validators.required],
            amount: [amount, [Validators.required, Validators.min(0)]],
            note: [note]
        });
    }

    addExpense() {
        this.expenses.push(this.expenseGroup());
    }

    removeExpense(index: number) {
        this.expenses.removeAt(index);
    }

    addBonus() {
        this.individualCommissions.push(this.bonusGroup());
    }

    removeBonus(index: number) {
        this.individualCommissions.removeAt(index);
    }

    totalExpenses(): number {
        return this.expenses.controls.reduce((sum, c) => sum + (Number(c.get('amount')?.value) || 0), 0);
    }

    previewNetCommission(): number {
        const totalCommission = Number(this.form.get('total_commission')?.value) || 0;
        return totalCommission - this.totalExpenses();
    }

    /** Pre-fills Product Person / Data Collector / Branch from the selected product; still editable by the accountant. */
    onProductChange(productId: number) {
        this.saleService.getProductDetail(productId).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.form.patchValue({
                        product_person_id: res.data.productPersonId ?? null,
                        data_collector_id: res.data.dcId ?? null,
                        branch_id: res.data.branchId ?? null
                    });
                }
            }
        });
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.form.reset({
            month: new Date().getMonth() + 1,
            year: new Date().getFullYear(),
            sale_date: new Date(),
            marketing_person_ids: [],
            support_staff_person_ids: []
        });
        this.expenses.clear();
        this.individualCommissions.clear();
        this.itemDialog = true;
    }

    editItem(item: Sale) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset({
            product_id: item.product_id,
            month: item.month,
            year: item.year,
            sale_date: new Date(item.sale_date),
            total_commission: item.total_commission,
            branch_id: item.branch_id,
            sale_person_id: item.sale_person_id,
            product_person_id: item.product_person_id,
            data_collector_id: item.data_collector_id,
            lead_source_person_id: item.lead_source_person_id,
            call_center_person_id: item.call_center_person_id,
            marketing_person_ids: (item.marketing_persons || []).map((p) => p.user_id),
            accounts_person_id: item.accounts_person_id,
            hr_person_id: item.hr_person_id,
            legal_person_id: item.legal_person_id,
            support_staff_person_ids: (item.support_staff_persons || []).map((p) => p.user_id),
            manager_id: item.manager_id,
            note: item.note
        });
        this.expenses.clear();
        (item.expenses || []).forEach((e) => this.expenses.push(this.expenseGroup(e.label, e.amount)));
        this.individualCommissions.clear();
        (item.individual_commissions || []).forEach((c) => this.individualCommissions.push(this.bonusGroup(c.user_id, c.amount, c.note ?? '')));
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
        const payload = {
            product_id: value.product_id,
            month: value.month,
            year: value.year,
            sale_date: new Date(value.sale_date).getTime(),
            total_commission: value.total_commission,
            branch_id: value.branch_id,
            sale_person_id: value.sale_person_id,
            product_person_id: value.product_person_id,
            data_collector_id: value.data_collector_id,
            lead_source_person_id: value.lead_source_person_id,
            call_center_person_id: value.call_center_person_id,
            marketing_person_ids: value.marketing_person_ids || [],
            accounts_person_id: value.accounts_person_id,
            hr_person_id: value.hr_person_id,
            legal_person_id: value.legal_person_id,
            support_staff_person_ids: value.support_staff_person_ids || [],
            manager_id: value.manager_id,
            note: value.note,
            expenses: value.expenses,
            individual_commissions: value.individual_commissions
        };

        this.saving = true;
        const request$ = this.isEditMode && this.currentEditId ? this.saleService.update({ ...payload, id: this.currentEditId }) : this.saleService.add(payload);

        request$.subscribe({
            next: (res) => {
                this.saving = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Sale ${this.isEditMode ? 'updated' : 'created'} successfully` });
                    this.hideDialog();
                    this.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                }
            },
            error: (err) => {
                this.saving = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' });
            }
        });
    }

    confirmSale(item: Sale) {
        this.confirmationService.confirm({
            message: 'Confirming a sale locks in the commission figures and generates commission for payroll. This cannot be undone. Continue?',
            header: 'Confirm Sale',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.saleService.confirm(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Confirmed', detail: 'Sale confirmed and commission generated' });
                            this.load();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Confirm failed' });
                        }
                    },
                    error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Confirm failed' })
                });
            }
        });
    }

    deleteItem(item: Sale) {
        this.confirmationService.confirm({
            message: 'Delete this draft sale?',
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.saleService.delete(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Sale deleted' });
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

    viewDetails(item: Sale) {
        this.saleService.getById(item.id).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.viewSale = res.data.sale;
                    this.viewEntries = res.data.commissionEntries || [];
                    this.viewDialog = true;
                }
            }
        });
    }

    viewTotalExpenses(): number {
        return (this.viewSale?.expenses || []).reduce((sum, e) => sum + (Number(e.amount) || 0), 0);
    }

    private namesOf(list?: { user?: { name: string } | null }[] | null): string {
        const names = (list || []).map((p) => p.user?.name).filter(Boolean);
        return names.length ? names.join(', ') : '-';
    }

    viewOverviewFields(): { label: string; value: string }[] {
        const s = this.viewSale;
        if (!s) return [];
        return [
            { label: 'Product', value: s.product?.propertyId || s.product?.title || '#' + s.product_id },
            { label: 'Branch', value: s.branch?.name || '-' },
            { label: 'Commission Period', value: this.periodLabel(s.month, s.year) },
            { label: 'Sale Date', value: s.sale_date ? new Date(s.sale_date).toLocaleDateString() : '-' }
        ];
    }

    viewParticipantFields(): { label: string; value: string }[] {
        const s = this.viewSale;
        if (!s) return [];
        return [
            { label: 'Sale Person', value: s.salePerson?.name || '-' },
            { label: 'Product Person', value: s.productPerson?.name || '-' },
            { label: 'Data Collector', value: s.dataCollector?.name || '-' },
            { label: 'Lead Source Person', value: s.leadSourcePerson?.name || '-' },
            { label: 'Manager', value: s.manager?.name || '-' }
        ];
    }

    viewSupportFields(): { label: string; value: string }[] {
        const s = this.viewSale;
        if (!s) return [];
        return [
            { label: 'Call Center Person', value: s.callCenterPerson?.name || '-' },
            { label: 'Marketing Person', value: this.namesOf(s.marketing_persons) },
            { label: 'Accounts Person', value: s.accountsPerson?.name || '-' },
            { label: 'HR Person', value: s.hrPerson?.name || '-' },
            { label: 'Legal Person', value: s.legalPerson?.name || '-' },
            { label: 'Support Staff', value: this.namesOf(s.support_staff_persons) }
        ];
    }

    confirmFromView() {
        if (!this.viewSale) return;
        const sale = this.viewSale;
        this.confirmationService.confirm({
            message: 'Confirming a sale locks in the commission figures and generates commission for payroll. This cannot be undone. Continue?',
            header: 'Confirm Sale',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.saleService.confirm(sale.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Confirmed', detail: 'Sale confirmed and commission generated' });
                            this.viewDialog = false;
                            this.load();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Confirm failed' });
                        }
                    },
                    error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Confirm failed' })
                });
            }
        });
    }

    participantLabel(type: string): string {
        return PARTICIPANT_LABELS[type] || type;
    }
}
