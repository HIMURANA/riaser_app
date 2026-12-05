import { LeadTokenService } from '@/lead-management/services/lead-token.service';
import { ProductPicker } from '@/shared/components/product-picker/product-picker';
import { CommonModule } from '@angular/common';
import { Component, effect, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';

/**
 * Token details of a lead: product, token amount, date and note. Opens for `leadId`, loads what is saved and lets the seller
 * fix it or fill what is missing (tokens saved before product and amount were required). Emits `saved` after a successful save.
 */
@Component({
    selector: 'app-token-edit-dialog',
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DatePickerModule, DialogModule, InputNumberModule, MessageModule, TextareaModule, ProductPicker],
    template: `
        <p-dialog [visible]="leadId() != null" (visibleChange)="!$event && closed.emit()" [modal]="true" [draggable]="false" header="Token details" [style]="{ width: '34rem', 'max-width': '96vw' }">
            @if (missing()) {
                <p-message severity="info" styleClass="mb-4">This token was saved before the product and amount were recorded. Add them now.</p-message>
            }
            @if (loadError()) {
                <p-message severity="error" styleClass="mb-4">{{ loadError() }}</p-message>
            }
            <form [formGroup]="form" class="flex flex-col gap-4">
                <div>
                    <label class="block mb-1">Token for which product?</label>
                    <app-product-picker formControlName="productId" [multiple]="false" [invalid]="isInvalid('productId')" />
                    @if (isInvalid('productId')) { <p-message severity="error" size="small" variant="simple" styleClass="mt-1">Choose the product</p-message> }
                </div>
                <div>
                    <label class="block mb-1">Token amount</label>
                    <p-inputnumber class="w-full" styleClass="w-full" formControlName="tokenAmount" [min]="0" [invalid]="isInvalid('tokenAmount')" />
                    @if (isInvalid('tokenAmount')) { <p-message severity="error" size="small" variant="simple" styleClass="mt-1">Must be more than 0</p-message> }
                </div>
                <div>
                    <label class="block mb-1">Token date</label>
                    <p-datepicker formControlName="activityAt" appendTo="body" dateFormat="dd/mm/yy" fluid />
                </div>
                <div>
                    <label class="block mb-1">Note</label>
                    <textarea pTextarea formControlName="remarks" class="w-full" rows="3" maxlength="1000"></textarea>
                </div>
            </form>
            <ng-template #footer>
                <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="closed.emit()" />
                <p-button label="Save" icon="pi pi-check" [loading]="saving()" [disabled]="loading()" (onClick)="save()" />
            </ng-template>
        </p-dialog>
    `
})
export class TokenEditDialog {
    private service = inject(LeadTokenService);
    private messageService = inject(MessageService);
    private fb = inject(FormBuilder);

    /** The lead whose token is edited; null keeps the dialog closed. */
    leadId = input<number | null>(null);
    saved = output<void>();
    closed = output<void>();

    loading = signal(false);
    saving = signal(false);
    /** True when the saved token has no product or amount yet. */
    missing = signal(false);
    loadError = signal<string | null>(null);

    form = this.fb.group({
        productId: this.fb.control<number | null>(null, Validators.required),
        tokenAmount: this.fb.control<number | null>(null, [Validators.required, Validators.min(1)]),
        activityAt: this.fb.control<Date | null>(null),
        remarks: this.fb.control<string>('', Validators.maxLength(1000))
    });

    constructor() {
        // Load the saved token each time the dialog opens for a lead.
        effect(() => {
            const id = this.leadId();
            if (id == null) return;
            this.missing.set(false);
            this.loadError.set(null);
            this.form.reset({ productId: null, tokenAmount: null, activityAt: new Date(), remarks: '' });
            this.loading.set(true);
            this.service.get(id).subscribe({
                next: (res) => {
                    this.loading.set(false);
                    const t = res.data;
                    if (!res.success || !t) {
                        this.loadError.set(res.message ?? 'This lead has no token step.');
                        return;
                    }
                    this.missing.set(!t.productId || !t.tokenAmount);
                    this.form.reset({ productId: t.productId, tokenAmount: t.tokenAmount, activityAt: new Date(t.activityAt), remarks: t.remarks ?? '' });
                },
                error: (err) => {
                    this.loading.set(false);
                    this.loadError.set(err.error?.message ?? 'Could not load the token.');
                }
            });
        });
    }

    save() {
        const id = this.leadId();
        if (id == null || this.saving() || this.loading()) return;
        this.form.markAllAsTouched();
        if (this.form.invalid) return;

        const v = this.form.getRawValue();
        this.saving.set(true);
        this.service
            .update(id, {
                product_id: v.productId!,
                token_amount: v.tokenAmount!,
                activity_at: v.activityAt ? v.activityAt.getTime() : null,
                remarks: v.remarks?.trim() || null
            })
            .subscribe({
                next: (res) => {
                    this.saving.set(false);
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Token details updated.' });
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

    isInvalid(name: 'productId' | 'tokenAmount') {
        const c = this.form.controls[name];
        return c.invalid && c.touched;
    }
}
