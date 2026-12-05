import { UploaderComponent } from '@/apps/files/uploader/uploader';
import { ProductOnboardStatus, PropertyChannel, PropertyChannelOptions } from '@/product/models/product.model';
import { ProductService } from '@/product/services/product.service';
import { OptionLabelPipe } from '@/shared/pipes/option-label.pipe';
import { ApiResponse } from '@/store/master/master.interface';
import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { CountryISO, NgxMaterialIntlTelInputComponent } from 'ngx-material-intl-tel-input';
import { toIntlPhone } from '@/shared/utils/phone';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { FileUploadModule } from 'primeng/fileupload';
import { InputGroupModule } from 'primeng/inputgroup';
import { InputGroupAddonModule } from 'primeng/inputgroupaddon';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { distinctUntilChanged, Subject, takeUntil } from 'rxjs';

@Component({
    selector: 'app-price-and-commission',
    imports: [
        OptionLabelPipe,

        FormsModule,
        ReactiveFormsModule,
        CommonModule,

        NgxMaterialIntlTelInputComponent,

        InputTextModule,
        CardModule,
        SelectModule,
        FileUploadModule,
        DialogModule,
        MessageModule,
        ButtonModule,
        InputGroupModule,
        InputGroupAddonModule,
        SelectButtonModule,
        InputNumberModule,

        UploaderComponent
    ],
    templateUrl: './price-and-commission.html',
    styleUrl: './price-and-commission.scss'
})
export class PriceAndCommission implements OnInit {
    visible = true;
    isLoading = false;

    propertyChannel = PropertyChannel;
    propertyChannelOptions = PropertyChannelOptions;

    preferredCountries: CountryISO[] = [CountryISO.Bangladesh, CountryISO.India, CountryISO.UnitedStates];
    selectedCountry = CountryISO.Bangladesh;

    private destroy$ = new Subject<void>();

    // guard to prevent responding to programmatic updates
    private programmaticUpdate = false;

    productPriceForm!: FormGroup;

    offerPriceControl!: AbstractControl;
    bottomPriceControl!: AbstractControl;
    commissionPercentControl!: AbstractControl;
    commissionFixedControl!: AbstractControl;
    commissionAmountControl!: AbstractControl;
    propertyChannelControl!: AbstractControl;
    companyNameControl!: AbstractControl;
    contactPersonControl!: AbstractControl;
    contactPhoneNoControl!: AbstractControl;
    agreementUploadControl!: AbstractControl;

    constructor(
        private productService: ProductService,
        private messageService: MessageService,
        private fb: FormBuilder,
        public ref: DynamicDialogRef,
        public config: DynamicDialogConfig
    ) {}

    ngOnInit(): void {
        const priceData = this.config.data.priceData;

        this.productPriceForm = this.fb.group({
            propertyId: [this.config.data.propertyId, Validators.required],
            offerPrice: [priceData?.offerPrice || null, [Validators.required]],
            bottomPrice: [priceData?.bottomPrice || null, [Validators.required]],
            commissionPercent: [{ value: priceData?.commissionPercent || null, disabled: !priceData?.bottomPrice && !this.bottomPriceControl?.value }, [Validators.max(100)]],
            commissionFixed: [priceData?.commissionFixed || null],
            commissionAmount: [{ value: priceData?.commissionAmount || null, disabled: true }, [Validators.required]],
            propertyChannel: [priceData?.propertyChannel?.toString() || PropertyChannel.InHouse, Validators.required],
            companyName: [priceData?.companyName || null],
            contactPerson: [priceData?.contactPerson || null],
            contactPhoneNo: [toIntlPhone(priceData?.contactPhoneNo)],
            agreementUpload: [null]
        });

        this.assignControlReferences();

        this.propertyChannelControl.valueChanges.subscribe((channel) => {
            if (channel !== PropertyChannel.InHouse.toString()) {
                this.companyNameControl.setValidators([Validators.required]);
                this.contactPersonControl.setValidators([Validators.required]);
                this.contactPhoneNoControl.setValidators([Validators.required]);
            } else {
                this.companyNameControl.clearValidators();
                this.contactPersonControl.clearValidators();
                this.contactPhoneNoControl.clearValidators();

                this.companyNameControl.setValue(null);
                this.contactPersonControl.setValue(null);
                this.contactPhoneNoControl.setValue(null);
            }
            this.companyNameControl.updateValueAndValidity();
            this.contactPersonControl.updateValueAndValidity();
            this.contactPhoneNoControl.updateValueAndValidity();
        });

        // 1) bottomPrice -> enable/disable percent and reset when missing
        this.bottomPriceControl.valueChanges.pipe(distinctUntilChanged(), takeUntil(this.destroy$)).subscribe((bpRaw) => {
            const bp = this.toNumber(bpRaw);
            if (bp != null && bp > 0) {
                if (this.commissionPercentControl.disabled) {
                    this.commissionPercentControl.enable({ emitEvent: false });
                }
            } else {
                // no bottom price — disable percent and reset amounts
                if (this.commissionPercentControl.enabled) {
                    this.commissionPercentControl.disable({ emitEvent: false });
                }
                this.programmaticUpdate = true;
                this.commissionFixedControl.setValue(null, { emitEvent: false });
                this.commissionPercentControl.setValue(null, { emitEvent: false });
                this.commissionAmountControl.setValue(null, { emitEvent: false });
                this.programmaticUpdate = false;
            }
        });

        // 2) percent -> update fixed & total (user edits percent)
        this.commissionPercentControl.valueChanges.pipe(distinctUntilChanged(), takeUntil(this.destroy$)).subscribe((pctRaw) => {
            if (this.programmaticUpdate) return;
            const pct = this.toNumber(pctRaw);
            const bp = this.toNumber(this.bottomPriceControl.value);

            if (!bp || pct === null || isNaN(pct)) {
                // clear or reset when percent emptied
                this.programmaticUpdate = true;
                this.commissionFixedControl.setValue(null, { emitEvent: false });
                this.commissionAmountControl.setValue(null, { emitEvent: false });
                this.programmaticUpdate = false;
                return;
            }

            const fixed = this.round((bp * pct) / 100);
            this.programmaticUpdate = true;
            // update fixed but don't emit its event (so its subscriber won't run)
            this.commissionFixedControl.setValue(fixed, { emitEvent: false });
            this.commissionAmountControl.setValue(fixed, { emitEvent: false });
            this.programmaticUpdate = false;
        });

        // 3) fixed -> update percent & total (user edits fixed)
        this.commissionFixedControl.valueChanges.pipe(distinctUntilChanged(), takeUntil(this.destroy$)).subscribe((fixedRaw) => {
            if (this.programmaticUpdate) return;
            const fixed = this.toNumber(fixedRaw);
            const bp = this.toNumber(this.bottomPriceControl.value);

            if (!bp || fixed === null || isNaN(fixed)) {
                // clear percent or reset when fixed emptied
                this.programmaticUpdate = true;
                this.commissionPercentControl.setValue(null, { emitEvent: false });
                this.commissionAmountControl.setValue(null, { emitEvent: false });
                this.programmaticUpdate = false;
                return;
            }

            const pct = this.round((fixed / bp) * 100);
            this.programmaticUpdate = true;
            this.commissionPercentControl.setValue(pct, { emitEvent: false });
            this.commissionAmountControl.setValue(fixed, { emitEvent: false });
            this.programmaticUpdate = false;
        });

        // Optional: initialize with current values if any
        const bpInit = this.toNumber(this.bottomPriceControl.value);
        if (!bpInit) {
            this.commissionPercentControl.disable({ emitEvent: false });
        }
    }

    onSave() {
        this.onSubmit();
    }

    onCancel() {
        this.visible = false;
        this.ref?.close();
    }

    onSubmit() {
        if (this.productPriceForm.invalid) {
            this.productPriceForm.markAllAsTouched();
            return;
        }

        this.isLoading = true;
        this.productService.addPrice(this.productPriceForm).subscribe({
            next: (response: ApiResponse<any>) => {
                if (response.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Added',
                        detail: 'Product Feature add successfully!'
                    });

                    this.productPriceForm.reset();
                    this.ref?.close(ProductOnboardStatus.AddPricingAndCommission);
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: response.data.message || 'Action failed.'
                    });
                }
                this.isLoading = false;
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong.'
                });
                this.isLoading = false;
            }
        });
    }

    isInvalid(controlName: string) {
        const control = this.productPriceForm.get(controlName);
        return control?.invalid && control.touched;
    }

    // safe parse helper
    private toNumber(v: any): number | null {
        if (v === null || v === undefined || v === '') return null;
        const n = typeof v === 'number' ? v : parseFloat(String(v));
        return Number.isFinite(n) ? n : null;
    }

    // rounding helper (2 decimals)
    private round(value: number, decimals = 2) {
        const factor = Math.pow(10, decimals);
        return Math.round((value + Number.EPSILON) * factor) / factor;
    }

    /** Private method to dynamically assign AbstractControl references */
    private assignControlReferences(): void {
        Object.keys(this.productPriceForm.controls).forEach((key) => {
            (this as any)[`${key}Control`] = this.productPriceForm.get(key) as AbstractControl;
        });
    }

    ngOnDestroy() {
        this.destroy$.next();
        this.destroy$.complete();
    }
}
