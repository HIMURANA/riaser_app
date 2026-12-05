import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { LeadRegistrationRow, LeadRegistrationTotals } from '@/lead-management/models/lead-registration.model';
import { LeadRegistrationService } from '@/lead-management/services/lead-registration.service';
import { PeriodFilter, PeriodRange } from '@/shared/components/period-filter/period-filter';
import { productLabel } from '@/shared/components/product-picker/product-picker';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { UserNamePipe } from '@/shared/pipes/user-name.pipe';
import { MenuStore } from '@/store/user/menu.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { RegistrationEditDialog } from '../registration-edit-dialog/registration-edit-dialog';

const NO_TOTALS: LeadRegistrationTotals = { count: 0, registrationAmount: 0, commissionAmount: 0 };

/** Registered Products: every product registered through a lead, with registration amount and commission. */
@Component({
    selector: 'app-lead-registrations',
    imports: [CommonModule, FormsModule, ButtonModule, IconFieldModule, InputIconModule, InputTextModule, MessageModule, TableModule, ToastModule, PeriodFilter, BdtAmountPipe, UserNamePipe, RegistrationEditDialog],
    templateUrl: './lead-registrations.html'
})
export class LeadRegistrations {
    private service = inject(LeadRegistrationService);
    private menuStore = inject(MenuStore);
    usersStore = inject(UsersStore);

    productLabel = productLabel;

    rows = signal<LeadRegistrationRow[]>([]);
    totals = signal<LeadRegistrationTotals>(NO_TOTALS);
    loading = signal(false);
    error = signal<string | null>(null);

    range = signal<PeriodRange>({ mode: 'monthly', from: null, to: null, label: '' });
    search = signal('');

    canEdit = computed(() => this.menuStore.hasPermission(ContentKeyEnum.LeadRegistrations, PermissionEnum.Write));

    /** The registration open in the edit dialog. */
    editing = signal<LeadRegistrationRow | null>(null);

    constructor() {
        this.usersStore.load();
        this.menuStore.load();
    }

    onRange(r: PeriodRange) {
        this.range.set(r);
        this.load();
    }

    load() {
        const r = this.range();
        this.loading.set(true);
        this.error.set(null);
        // The period's end is exclusive; the API compares inclusively.
        this.service.list({ from: r.from, to: r.to != null ? r.to - 1 : null, seller: null, search: this.search() }).subscribe({
            next: (res) => {
                if (res.success) {
                    this.rows.set(res.data);
                    this.totals.set(res.totals);
                } else {
                    this.error.set(res.message ?? 'Could not load registrations.');
                }
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(err.error?.message ?? 'Could not load registrations.');
                this.loading.set(false);
            }
        });
    }

    onSaved() {
        this.editing.set(null);
        this.load();
    }
}
