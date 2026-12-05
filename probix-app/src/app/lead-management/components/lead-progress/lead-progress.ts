import { CommonModule } from '@angular/common';
import { Component, effect, inject, OnInit } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, ValidatorFn, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';

import { CountryISO, NgxMaterialIntlTelInputComponent } from 'ngx-material-intl-tel-input';

import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { MultiSelectModule } from 'primeng/multiselect';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { SliderModule } from 'primeng/slider';
import { TabsModule } from 'primeng/tabs';
import { ToggleSwitch } from 'primeng/toggleswitch';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';

import { ToolbarModule } from 'primeng/toolbar';

import { timer } from 'rxjs';

import { ApiResponse } from '@/store/master/master.interface';
import { FollowUpTypeEnum } from '@/product/models/product.model';
import { MessageService } from 'primeng/api';
import { propertyTypeNamePipe } from '@/shared/pipes/property-type-name.pipe';
import { InputNumberModule } from 'primeng/inputnumber';
import { ClientTypeEnum, Lead, LeadActivity, LeadActivityStatus, LeadProgressRequest, LeadRequest, LeadSteps, LeadUpdateRequest, PriceMatchOptions } from '@/lead-management/models/lead.model';
import { LeadService } from '@/lead-management/services/lead.service';
import { SkeletonLoader } from '@/shared/components/skeleton-loader/skeleton-loader';
import { DialogModule } from 'primeng/dialog';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { TableModule } from 'primeng/table';
import { httpResource } from '@angular/common/http';
import { environment } from '@/environments/environment';
import { TagModule } from 'primeng/tag';
import { UsersStore } from '@/store/user/users.store';
import { UserNamePipe } from '@/shared/pipes/user-name.pipe';
import { ProductPicker } from '@/shared/components/product-picker/product-picker';
import { describeNextFollowUp, NextFollowUp, nextFollowUpGroup, nextFollowUpPayload, NextFollowUpValue } from '@/shared/components/next-follow-up/next-follow-up';

const API_BASE = environment.apiBaseUrl;

@Component({
    selector: 'app-lead-progress',
    imports: [
        propertyTypeNamePipe,
        UserNamePipe,

        CommonModule,
        FormsModule,
        ReactiveFormsModule,
        RouterModule,

        NgxMaterialIntlTelInputComponent,
        // PrimeNG
        ToggleSwitch,
        TagModule,
        InputTextModule,
        SelectButtonModule,
        SliderModule,
        MultiSelectModule,
        ButtonModule,
        SelectModule,
        TabsModule,
        CardModule,
        DatePickerModule,
        MessageModule,
        ToolbarModule,
        TextareaModule,
        InputNumberModule,
        DialogModule,
        TableModule,

        SkeletonLoader,
        NextFollowUp,
        ProductPicker
    ],
    templateUrl: './lead-progress.html',
    styleUrl: './lead-progress.scss'
})
export class LeadProgress implements OnInit {
    apiUrl = (path: string) => `${API_BASE}/lead/${path}`;

    usersStore = inject(UsersStore);
    private route = inject(ActivatedRoute);

    visible = true;
    isLoading = false;
    title!: string;

    priceMatchOptions = PriceMatchOptions;
    leadActivityStatus = LeadActivityStatus;

    activitySteps = LeadSteps;
    followUpType = FollowUpTypeEnum;

    lead?: Lead;
    activities: LeadActivity[] = [];
    schedules: any;
    status?: LeadActivityStatus;

    users = this.usersStore.users();

    leadDetails = httpResource<ApiResponse<any>>(() => {
        return this.apiUrl(`details?leadId=${this.config.data.leadId}`);
    });

    leadForm: FormGroup = new FormGroup({});

    /** Next follow-up block: required for every step except Registration. */
    nextGroup!: FormGroup;

    /** Name of the step the lead is moving to (used in the instruction text). */
    get stepName(): string {
        return this.activitySteps.find((s) => s.value === this.status)?.label ?? '';
    }

    /** Token and Registration are recorded against one product. */
    get needsProduct(): boolean {
        return this.status === this.leadActivityStatus.Token || this.status === this.leadActivityStatus.Registration;
    }

    get needsNextFollowUp(): boolean {
        return this.status !== this.leadActivityStatus.Registration;
    }

    // Form control references will be created dynamically
    leadIdControl!: AbstractControl;
    statusControl!: AbstractControl;
    activityAtControl!: AbstractControl;
    priceMatchControl!: AbstractControl;
    offeredPriceControl!: AbstractControl;
    productIdControl!: AbstractControl;
    tokenAmountControl!: AbstractControl;
    registrationAmountControl!: AbstractControl;
    commissionAmountControl!: AbstractControl;
    remarksControl!: AbstractControl;

    baseValidators = [Validators.minLength(3), Validators.maxLength(500)];

    formSubmitted = false;

    constructor(
        private fb: FormBuilder,
        private messageService: MessageService,
        private readonly leadService: LeadService,
        public ref: DynamicDialogRef,
        public config: DynamicDialogConfig
    ) {
        this.status = config.data.status;

        this.nextGroup = nextFollowUpGroup(this.fb);
        this.initForm();

        effect(() => {
            this.schedules = this.leadDetails.value()?.data.schedules.filter((s: any) => s.isCompleted && s.followUpType == this.followUpType.Visiting);

            this.lead = this.leadDetails.value()?.data.lead;
            this.activities = this.leadDetails.value()?.data.leadActivities?.map((activity: LeadActivity) => {
                return {
                    ...activity,
                    step: this.activitySteps.filter((s) => s.value == activity.status)[0]
                };
            });
        });
    }

    ngOnInit(): void {
        if (!this.status) return;
        this.applyStatusRules(this.status);
    }

    onSave() {
        this.formSubmitted = true;
        this.isLoading = true;

        this.nextGroup.markAllAsTouched();
        if (this.leadForm.invalid || (this.needsNextFollowUp && this.nextGroup.invalid)) {
            timer(300).subscribe(() => (this.isLoading = false));
            return;
        }

        // ✅ getRawValue includes disabled controls
        const raw = this.leadForm.getRawValue();
        const nextValue: NextFollowUpValue = this.nextGroup.getRawValue();

        const payload: LeadProgressRequest = {
            lead_id: raw.leadId, // or based on your logic
            status: raw.status,
            activity_at: new Date(raw.activityAt).getTime(),
            price_match: raw.priceMatch,
            offered_price: raw.offeredPrice,
            token_amount: raw.tokenAmount,
            ...(this.needsProduct && raw.productId ? { productIds: [raw.productId as number] } : {}),
            ...(this.status === this.leadActivityStatus.Registration ? { registration_amount: raw.registrationAmount, commission_amount: raw.commissionAmount } : {}),
            remarks: raw.remarks,
            ...(this.needsNextFollowUp ? nextFollowUpPayload(nextValue) : {})
        };

        this.leadService.onProgress(payload).subscribe({
            next: (res: ApiResponse<any>) => {
                if (res.success) {
                    const closed: number = (res as any).completedCount ?? 0;
                    this.messageService.add({
                        severity: 'success',
                        summary: this.needsNextFollowUp ? 'Moved to ' + this.stepName : 'Lead registered',
                        detail: this.needsNextFollowUp
                            ? `${closed ? 'Your follow-up was marked done. ' : ''}Next follow-up: ${describeNextFollowUp(nextValue)}`
                            : `${closed ? closed + ' open follow-up(s) marked done.' : 'Lead update successfully'}`,
                        life: 8000
                    });
                    this.leadForm.reset();
                    this.ref?.close();
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: res.message || res.data || 'Action failed'
                    });
                }
                this.isLoading = false;
                this.formSubmitted = false;
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong'
                });
                this.isLoading = false;
                this.formSubmitted = false;
            }
        });
    }

    onCancel() {
        this.visible = false;
        this.ref?.close();
    }

    isInvalid(controlName: string) {
        const control = this.leadForm.get(controlName);
        return control?.invalid && (control.touched || this.formSubmitted);
    }

    /** Private method to create form and assign control references */
    private initForm(): void {
        this.leadForm = this.fb.group({
            leadId: [this.config.data.leadId, [Validators.required]],
            status: [this.status, [Validators.required]],
            activityAt: [null],
            priceMatch: [null],
            offeredPrice: [null],
            productId: [null],
            tokenAmount: [null],
            registrationAmount: [null],
            commissionAmount: [null],
            remarks: [null]
        });

        this.assignControlReferences();
    }

    private applyStatusRules(status: LeadActivityStatus): void {
        // Registration ends the follow-ups; every other step needs a fresh one.
        if (status === this.leadActivityStatus.Registration) this.nextGroup.disable();
        else this.nextGroup.enable();

        // 1️⃣ Clear all validators first (CRITICAL FIX)
        this.clearAllValidators();

        // 2️⃣ Status configuration
        const statusMap: Partial<
            Record<
                LeadActivityStatus,
                {
                    title: string;
                    requiredControls?: AbstractControl[];
                }
            >
        > = {
            [this.leadActivityStatus.Prospect]: {
                title: 'Lead to Prospect'
            },

            [this.leadActivityStatus.HighProspect]: {
                title: 'Prospect to High Prospect',
                requiredControls: [this.priceMatchControl, this.offeredPriceControl]
            },

            [this.leadActivityStatus.Token]: {
                title: 'High Prospect to Token',
                requiredControls: [this.productIdControl, this.tokenAmountControl, this.activityAtControl]
            },

            [this.leadActivityStatus.Registration]: {
                title: 'Token to Registration',
                requiredControls: [this.productIdControl, this.registrationAmountControl, this.commissionAmountControl, this.activityAtControl]
            }
        };

        // 3️⃣ Apply config
        const config = statusMap[status];
        if (!config) return;

        this.title = config.title;

        config.requiredControls?.forEach((control) => {
            const validators: ValidatorFn[] = [Validators.required];
            // Token and registration amounts must be above 0; commission may be 0.
            if (control === this.tokenAmountControl || control === this.registrationAmountControl) validators.push(Validators.min(1));
            if (control === this.commissionAmountControl) validators.push(Validators.min(0));
            control?.setValidators(validators);
            control?.updateValueAndValidity();
        });
    }

    private clearAllValidators(): void {
        [this.priceMatchControl, this.offeredPriceControl, this.productIdControl, this.tokenAmountControl, this.registrationAmountControl, this.commissionAmountControl, this.activityAtControl].forEach((control) => {
            control?.clearValidators();
            control?.updateValueAndValidity({ emitEvent: false });
        });
    }

    /** Private method to dynamically assign AbstractControl references */
    private assignControlReferences(): void {
        Object.keys(this.leadForm.controls).forEach((key) => {
            (this as any)[`${key}Control`] = this.leadForm.get(key) as AbstractControl;
        });
    }
}
