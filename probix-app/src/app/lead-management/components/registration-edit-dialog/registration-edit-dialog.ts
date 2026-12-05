import { LeadRegistrationRow } from '@/lead-management/models/lead-registration.model';
import { LeadRegistrationService } from '@/lead-management/services/lead-registration.service';
import { ProductOption, ProductPicker, productLabel } from '@/shared/components/product-picker/product-picker';
import { CommonModule } from '@angular/common';
import { Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';

/**
 * Edit a lead's registration: product, registration amount, commission, date and note.
 * Open it by passing the registration; it closes itself (and emits `saved`) after a successful save.
 */
@Component({
    selector: 'app-registration-edit-dialog',
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DatePickerModule, DialogModule, InputNumberModule, MessageModule, TextareaModule, ProductPicker],
    template: `
        <p-dialog [visible]="isOpen()" (visibleChange)="!$event && closed.emit()" [modal]="true" [draggable]="false" [header]="registration() ? 'Edit registration' : 'Add registration details'" [style]="{ width: '34rem', 'max-width': '96vw' }">
            @if (!registration()) {
                <p-message severity="info" styleClass="mb-4">This lead was registered before the product, amounts and commission were recorded. Add them now.</p-message>
            }
            <form [formGroup]="form" class="flex flex-col gap-4">
                <div>
                    <label class="block mb-1">Registered product</label>
                    <app-product-picker formControlName="productId" [multiple]="false" [extra]="currentProduct()" [invalid]="isInvalid('productId')" />
                    @if (isInvalid('productId')) { <p-message severity="error" size="small" variant="simple" styleClass="mt-1">Choose the product</p-message> }
                    <small class="text-muted-color">Changing the product frees the old one and marks the new one as registered.</small>
                </div>
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                    <div>
                        <label class="block mb-1">Registration amount</label>
                        <p-inputnumber class="w-full" styleClass="w-full" formControlName="registrationAmount" [min]="0" [invalid]="isInvalid('registrationAmount')" />
                        @if (isInvalid('registrationAmount')) { <p-message severity="error" size="small" variant="simple" styleClass="mt-1">Must be more than 0</p-message> }
                    </div>
                    <div>
                        <label class="block mb-1">Commission amount</label>
                        <p-inputnumber class="w-full" styleClass="w-full" formControlName="commissionAmount" [min]="0" [invalid]="isInvalid('commissionAmount')" />
                        @if (isInvalid('commissionAmount')) { <p-message severity="error" size="small" variant="simple" styleClass="mt-1">Required (0 or more)</p-message> }
                    </div>
                </div>
                <div>
                    <label class="block mb-1">Registration date</label>
                    <p-datepicker formControlName="registeredAt" appendTo="body" dateFormat="dd/mm/yy" fluid />
                </div>
                <div>
                    <label class="block mb-1">Note</label>
                    <textarea pTextarea formControlName="remarks" class="w-full" rows="3" maxlength="1000"></textarea>
                </div>
            </form>
            <ng-template #footer>
                <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="closed.emit()" />
                <p-button label="Save" icon="pi pi-check" [loading]="saving()" (onClick)="save()" />
            </ng-template>
        </p-dialog>
    `
})
export class RegistrationEditDialog {
    private service = inject(LeadRegistrationService);
    private messageService = inject(MessageService);
    private fb = inject(FormBuilder);

    /** The registration to edit; null keeps the dialog closed. */
    registration = input<LeadRegistrationRow | null>(null);
    /** Set (with no registration) to add the details of a lead that was registered before they were recorded. */
    addForLeadId = input<number | null>(null);
    saved = output<void>();
    closed = output<void>();

    saving = signal(false);

    isOpen = computed(() => !!this.registration() || this.addForLeadId() != null);

    /** The product already registered stays selectable even though it is no longer on the onboarded list. */
    currentProduct = computed<ProductOption[]>(() => {
        const r = this.registration();
        return r ? [{ value: r.productId, label: productLabel({ id: r.productId, propertyId: r.propertyCode, houseNo: r.houseNo, road: r.road, areaName: r.areaName, zoneName: r.zoneName }) }] : [];
    });

    form = this.fb.group({
        productId: this.fb.control<number | null>(null, Validators.required),
        registrationAmount: this.fb.control<number | null>(null, [Validators.required, Validators.min(1)]),
        commissionAmount: this.fb.control<number | null>(null, [Validators.required, Validators.min(0)]),
        registeredAt: this.fb.control<Date | null>(null),
        remarks: this.fb.control<string>('', Validators.maxLength(1000))
    });

    constructor() {
        // Fill the form each time a registration is opened.
        effect(() => {
            const r = this.registration();
            if (!r) {
                if (this.addForLeadId() != null) this.form.reset({ productId: null, registrationAmount: null, commissionAmount: null, registeredAt: new Date(), remarks: '' });
                return;
            }
            this.form.reset({
                productId: r.productId,
                registrationAmount: r.registrationAmount,
                commissionAmount: r.commissionAmount,
                registeredAt: new Date(r.registeredAt),
                remarks: r.remarks ?? ''
            });
        });
    }

    save() {
        const row = this.registration();
        const leadId = this.addForLeadId();
        if ((!row && leadId == null) || this.saving()) return;
        this.form.markAllAsTouched();
        if (this.form.invalid) return;

        const v = this.form.getRawValue();
        const body = {
            product_id: v.productId!,
            registration_amount: v.registrationAmount!,
            commission_amount: v.commissionAmount!,
            registered_at: v.registeredAt ? v.registeredAt.getTime() : null,
            remarks: v.remarks?.trim() || null
        };
        this.saving.set(true);
        (row ? this.service.update(row.id, body) : this.service.create({ ...body, lead_id: leadId! }))
            .subscribe({
                next: (res) => {
                    this.saving.set(false);
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Registration updated.' });
                        this.saved.emit();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Update failed.' });
                    }
                },
                error: (err) => {
                    this.saving.set(false);
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message ?? 'Something went wrong.' });
                }
            });
    }

    isInvalid(name: 'productId' | 'registrationAmount' | 'commissionAmount') {
        const c = this.form.controls[name];
        return c.invalid && c.touched;
    }
}
