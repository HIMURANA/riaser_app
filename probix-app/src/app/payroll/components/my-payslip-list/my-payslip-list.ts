import { CommonModule } from '@angular/common';
import { Component, inject, Input, OnChanges, SimpleChanges } from '@angular/core';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { PayrollService } from '../../services/payroll.service';
import { MONTH_OPTIONS, Payslip } from '../../models/payroll.model';

@Component({
    selector: 'app-my-payslip-list',
    standalone: true,
    imports: [CommonModule, TableModule, ButtonModule, TagModule, ToastModule],
    providers: [MessageService],
    templateUrl: './my-payslip-list.html'
})
export class MyPayslipList implements OnChanges {
    @Input() userId!: number;

    private payrollService = inject(PayrollService);
    private messageService = inject(MessageService);

    monthOptions = MONTH_OPTIONS;
    items: Payslip[] = [];
    loading = false;
    downloadingId: number | null = null;

    ngOnChanges(changes: SimpleChanges) {
        if (changes['userId'] && this.userId) {
            this.load();
        }
    }

    load() {
        this.loading = true;
        this.payrollService.getForUser(this.userId).subscribe({
            next: (res) => {
                this.loading = false;
                if (res.success) this.items = res.data || [];
            },
            error: () => {
                this.loading = false;
            }
        });
    }

    monthLabel(month: number): string {
        return this.monthOptions.find((o) => o.value === month)?.label || String(month);
    }

    download(payslip: Payslip) {
        this.downloadingId = payslip.id;
        this.payrollService.downloadPayslipPdf(payslip.id).subscribe({
            next: (blob) => {
                this.downloadingId = null;
                const url = window.URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = url;
                a.download = `Payslip_${this.monthLabel(payslip.month)}_${payslip.year}.pdf`;
                document.body.appendChild(a);
                a.click();
                a.remove();
                window.URL.revokeObjectURL(url);
            },
            error: (err) => {
                this.downloadingId = null;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Failed to download payslip' });
            }
        });
    }
}
