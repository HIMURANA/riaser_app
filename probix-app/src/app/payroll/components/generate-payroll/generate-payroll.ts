import { CommonModule } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { TableModule } from 'primeng/table';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { InputNumberModule } from 'primeng/inputnumber';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TextareaModule } from 'primeng/textarea';
import { PopoverModule } from 'primeng/popover';
import { MessageService, ConfirmationService } from 'primeng/api';
import { PayrollService } from '../../services/payroll.service';
import { PayrollAdjustmentService } from '../../services/payroll-adjustment.service';
import { PayHeadTypeService } from '../../services/pay-head-type.service';
import { MONTH_OPTIONS, Payslip, PayrollRun, PayHeadType, PayrollAdjustment } from '../../models/payroll.model';
import { MasterDataStore } from '@/store/master/master-data.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonService } from '@/shared/services/common.service';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

// Payroll is attendance-driven, so the running month's data isn't final yet —
// only a fully completed past month can be generated.
function currentYearMonth(): { year: number; month: number } {
    const now = new Date();
    return { year: now.getFullYear(), month: now.getMonth() + 1 };
}

function previousYearMonth(): { year: number; month: number } {
    const { year, month } = currentYearMonth();
    return month === 1 ? { year: year - 1, month: 12 } : { year, month: month - 1 };
}

@Component({
    selector: 'app-generate-payroll',
    standalone: true,
    imports: [CommonModule, FormsModule, ReactiveFormsModule, ButtonModule, TableModule, SelectModule, DatePickerModule, InputNumberModule, DialogModule, TagModule, ToastModule, TooltipModule, ConfirmDialogModule, SelectButtonModule, TextareaModule, PopoverModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './generate-payroll.html',
    styleUrl: './generate-payroll.scss'
})
export class GeneratePayroll implements OnInit {
    private payrollService = inject(PayrollService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);
    private commonService = inject(CommonService);
    masterDataStore = inject(MasterDataStore);
    usersStore = inject(UsersStore);

    private fb = inject(FormBuilder);
    private adjustmentService = inject(PayrollAdjustmentService);
    private payHeadTypeService = inject(PayHeadTypeService);
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    monthOptions = MONTH_OPTIONS;

    private defaultSelection = previousYearMonth();
    selectedMonth = this.defaultSelection.month;
    selectedYear = this.defaultSelection.year;
    selectedBranchId: number | null = null;
    selectedDepartmentId: number | null = null;

    isGenerating = false;
    isFinalizing = false;

    adjustmentDialog = false;
    manualPayHeadTypes: PayHeadType[] = [];
    adjustmentCategoryOptions = [
        { label: 'Allowance', value: 'Allowance' },
        { label: 'Deduction', value: 'Deduction' }
    ];

    adjForm: FormGroup = this.fb.group({
        user_id: [null, Validators.required],
        category: ['Deduction', Validators.required],
        pay_head_type_id: [null, Validators.required],
        month: [null, Validators.required],
        year: [null, Validators.required],
        amount: [null, [Validators.required, Validators.min(0.01)]],
        reason: ['', Validators.required]
    });

    get filteredPayHeadTypes(): PayHeadType[] {
        const cat = this.adjForm.get('category')?.value;
        return this.manualPayHeadTypes.filter((t) => t.category === cat);
    }
    currentRun: PayrollRun | null = null;
    payslips: Payslip[] = [];
    adjustments: PayrollAdjustment[] = [];

    // ── Search & status filter (mirrors Daily Attendance's search bar + stat pills) ──
    searchQuery = '';
    statusFilter: 'all' | 'Draft' | 'Finalized' = 'all';



    ngOnInit() {
        this.masterDataStore.loadAll();
        this.usersStore.load();
        
        this.payHeadTypeService.getAll().subscribe({
            next: (res) => {
                if (res.success) this.manualPayHeadTypes = (res.data || []).filter((t) => t.calculation_type === 'Manual');
            }
        });

        this.onFilterChange();
    }

    /** Avatar/employee-id/designation/department/branch for a payslip row, resolved the same way as Daily Attendance. */
    employeeInfo(userId: number): { avatar: string; employeeId: string | null; designation: string; department: string; branch: string } {
        const match = this.usersStore.users().find((u) => u.user?.id === userId);
        const firstRole = match?.roles && match.roles.length > 0 ? match.roles[0] : null;

        return {
            avatar: this.commonService.getAvatarUrl(match?.user?.imgUrl, match?.user?.name, { size: 64, background: '6366f1', color: 'fff' }),
            employeeId: match?.user?.employeeId ?? null,
            designation: firstRole?.role?.name || 'Employee',
            department: firstRole?.role?.department?.name || '—',
            branch: firstRole?.branch?.name || '—'
        };
    }

    /** Payslip rows matching the current search text and status filter. */
    get filteredPayslips(): Payslip[] {
        const q = this.searchQuery.toLowerCase().trim();
        return this.payslips.filter((p) => {
            const emp = this.employeeInfo(p.user_id);
            const matchesSearch =
                !q ||
                (p.user?.name ?? '').toLowerCase().includes(q) ||
                (emp.employeeId ?? '').toLowerCase().includes(q) ||
                emp.designation.toLowerCase().includes(q) ||
                emp.department.toLowerCase().includes(q) ||
                emp.branch.toLowerCase().includes(q);
            const matchesStatus = this.statusFilter === 'all' || p.status === this.statusFilter;
            return matchesSearch && matchesStatus;
        });
    }

    get hasPendingAdjustments(): boolean {
        // Collect all adjustment IDs that are currently included in the generated draft payslips
        const appliedAdjustmentIds = new Set<number>();
        this.filteredPayslips.forEach(p => {
            if (p.status === 'Draft' && p.lines) {
                p.lines.forEach(l => {
                    if (l.source_adjustment_id) appliedAdjustmentIds.add(l.source_adjustment_id);
                });
            }
        });

        const payslipUserIds = new Set(this.filteredPayslips.map(p => p.user_id));
        return this.adjustments.some(a => 
            a.status === 'Pending' && 
            payslipUserIds.has(a.user_id) && 
            !appliedAdjustmentIds.has(a.id)
        );
    }

    /** Counts for the stat pills above the table. */
    get payrollStats() {
        return {
            total: this.payslips.length,
            draft: this.payslips.filter((p) => p.status === 'Draft').length,
            finalized: this.payslips.filter((p) => p.status === 'Finalized').length
        };
    }

    /** Column sums for the table's fixed totals footer, over whatever rows are currently visible. */
    get payrollTotals() {
        const rows = this.filteredPayslips;
        return {
            gross: rows.reduce((s, p) => s + (p.gross_salary || 0), 0),
            present: rows.reduce((s, p) => s + (p.present_days || 0), 0),
            absent: rows.reduce((s, p) => s + (p.absent_days || 0), 0),
            late: rows.reduce((s, p) => s + (p.late_count || 0), 0),
            earnings: rows.reduce((s, p) => s + (p.total_earnings || 0), 0),
            deductions: rows.reduce((s, p) => s + (p.total_deductions || 0), 0),
            net: rows.reduce((s, p) => s + (p.net_pay || 0), 0)
        };
    }

    onSearch(value: string) {
        this.searchQuery = value;
    }

    setFilter(f: 'all' | 'Draft' | 'Finalized') {
        this.statusFilter = f;
    }

    onFilterChange() {
        this.currentRun = null;
        this.payslips = [];
        if (this.isPastMonthSelected) {
            this.loadExistingRun();
        }
    }

    get branchOptions() {
        const allBranches = this.masterDataStore.items().branches || [];
        if (!this.selectedDepartmentId) return allBranches;

        const activeUsers = this.usersStore.users().filter(u => u.user?.isActive !== false);
        const validIds = new Set<number>();
        activeUsers.forEach(u => {
            u.roles?.forEach(r => {
                if (r.role?.departmentId === this.selectedDepartmentId && r.branchId) {
                    validIds.add(r.branchId);
                }
            });
        });
        return allBranches.filter(b => validIds.has(b.id));
    }

    get departmentOptions() {
        const allDepts = this.masterDataStore.items().departments || [];
        if (!this.selectedBranchId) return allDepts;

        const activeUsers = this.usersStore.users().filter(u => u.user?.isActive !== false);
        const validIds = new Set<number>();
        activeUsers.forEach(u => {
            u.roles?.forEach(r => {
                if (r.branchId === this.selectedBranchId && r.role?.departmentId) {
                    validIds.add(r.role.departmentId);
                }
            });
        });
        return allDepts.filter(d => validIds.has(d.id));
    }

    /** Month dropdown options for the selected year, with the running month and any future month disabled. */
    get monthOptionsForYear(): { label: string; value: number; disabled: boolean }[] {
        const { year: curYear, month: curMonth } = currentYearMonth();
        return this.monthOptions.map((o) => ({
            ...o,
            disabled: this.selectedYear > curYear || (this.selectedYear === curYear && o.value >= curMonth)
        }));
    }

    /** True only when the selected month/year is a fully completed past month. */
    get isPastMonthSelected(): boolean {
        const { year: curYear, month: curMonth } = currentYearMonth();
        return this.selectedYear < curYear || (this.selectedYear === curYear && this.selectedMonth < curMonth);
    }

    private loadExistingRun() {
        this.payrollService.getRuns(this.selectedYear, this.selectedMonth).subscribe({
            next: (res) => {
                if (res.success && res.data?.length) {
                    // Prefer a run matching the current branch/department filter, if any.
                    const match = res.data.find((r: any) => r.branch_id === this.selectedBranchId && r.department_id === this.selectedDepartmentId) || res.data[0];
                    this.currentRun = match;
                } else {
                    this.currentRun = null;
                }
                
                this.loadPayslips();
            }
        });
    }

    generate() {
        if (!this.isPastMonthSelected) {
            this.messageService.add({ severity: 'warn', summary: 'Invalid month', detail: 'Payroll can only be generated for a completed past month.' });
            return;
        }

        this.isGenerating = true;
        this.payrollService
            .generate({
                month: this.selectedMonth,
                year: this.selectedYear,
                branch_id: this.selectedBranchId,
                department_id: this.selectedDepartmentId
            })
            .subscribe({
                next: (res) => {
                    this.isGenerating = false;
                    if (res.success && res.data) {
                        this.currentRun = res.data.run;
                        this.messageService.add({
                            severity: 'success',
                            summary: 'Payroll Generated',
                            detail: `${res.data.generated.length} payslip(s) generated${res.data.errors.length ? `, ${res.data.errors.length} skipped` : ''}.`
                        });
                        this.loadPayslips();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Generation failed' });
                    }
                },
                error: (err) => {
                    this.isGenerating = false;
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Generation failed' });
                    // Generation loops per-employee against a remote DB and can be slow enough to error
                    // client-side (timeout/dropped connection) after the server already committed the
                    // regeneration. Reload so the pending-adjustment blink / Finalize button reflect
                    // the true server state instead of the stale pre-regenerate one.
                    this.loadPayslips();
                }
            });
    }

    loadPayslips() {
        this.payrollService.getPayslips(this.selectedYear, this.selectedMonth, this.selectedBranchId, this.selectedDepartmentId).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    // Deduplicate by user_id, preferring Finalized over Draft, and then newer IDs
                    const map = new Map<number, Payslip>();
                    res.data.forEach(p => {
                        const existing = map.get(p.user_id);
                        if (!existing) {
                            map.set(p.user_id, p);
                        } else {
                            // If new one is Finalized and old one isn't, replace
                            if (p.status === 'Finalized' && existing.status !== 'Finalized') {
                                map.set(p.user_id, p);
                            } 
                            // If both are same status, take the one with higher ID
                            else if (p.status === existing.status && p.id > existing.id) {
                                map.set(p.user_id, p);
                            }
                        }
                    });
                    this.payslips = Array.from(map.values());
                } else {
                    this.payslips = [];
                }
            }
        });

        // Fetch adjustments to display and block finalization
        this.adjustmentService.getAll({ month: this.selectedMonth, year: this.selectedYear }).subscribe({
            next: (res) => {
                if (res.success) {
                    this.adjustments = res.data || [];
                } else {
                    this.adjustments = [];
                }
            }
        });
    }

    getAdjustmentsForUser(userId: number): PayrollAdjustment[] {
        return this.adjustments.filter(a => a.user_id === userId);
    }



    finalize() {
        if (!this.currentRun) return;
        this.confirmationService.confirm({
            message: 'Finalizing locks this payroll run — payslips can no longer be regenerated and pending adjustments will be marked as applied. Continue?',
            header: 'Finalize Payroll',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.isFinalizing = true;
                this.payrollService.finalizeRun(this.currentRun!.id).subscribe({
                    next: (res) => {
                        this.isFinalizing = false;
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Finalized', detail: 'Payroll run finalized' });
                            this.currentRun!.status = 'Finalized';
                            this.loadPayslips();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Finalize failed' });
                        }
                    },
                    error: (err) => {
                        this.isFinalizing = false;
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Finalize failed' });
                        // Same rationale as generate()'s error handler: reconcile with the server
                        // (including run status) in case finalize actually committed before the
                        // client saw the error.
                        this.loadExistingRun();
                    }
                });
            }
        });
    }

    downloadPdf(payslip: Payslip) {
        this.payrollService.downloadPayslipPdf(payslip.id).subscribe({
            next: (blob) => {
                const url = window.URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = url;
                const name = (payslip.user?.name || 'Employee').replace(/[^\w\- ]+/g, '');
                a.download = `${name}_Payslip_${payslip.month}_${payslip.year}.pdf`;
                document.body.appendChild(a);
                a.click();
                a.remove();
                window.URL.revokeObjectURL(url);
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to download payslip' });
            }
        });
    }

    earningLines(payslip: Payslip) {
        return (payslip.lines || []).filter((l) => l.line_type === 'Allowance');
    }

    deductionLines(payslip: Payslip) {
        return (payslip.lines || []).filter((l) => l.line_type === 'Deduction');
    }

    absentDeductionAmount(payslip: Payslip): number {
        return payslip.lines?.find(l => l.label.toLowerCase() === 'absent')?.amount || 0;
    }

    lateDeductionAmount(payslip: Payslip): number {
        return payslip.lines?.find(l => l.label.toLowerCase() === 'late')?.amount || 0;
    }

    openAdjustmentDialog(payslip: Payslip) {
        this.adjForm.reset({
            user_id: payslip.user_id,
            category: 'Deduction',
            month: payslip.month,
            year: payslip.year
        });
        this.adjustmentDialog = true;
    }

    onAdjCategoryChange() {
        this.adjForm.get('pay_head_type_id')?.reset();
    }

    saveAdjustment() {
        if (this.adjForm.invalid) {
            this.adjForm.markAllAsTouched();
            return;
        }

        this.adjustmentService.add(this.adjForm.value).subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Adjustment added. Please regenerate payroll to apply it.' });
                    this.adjustmentDialog = false;
                    this.loadPayslips(); // Refresh adjustments and block finalization
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                }
            },
            error: (err) => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' });
            }
        });
    }
}
