import { MenuStore } from '@/store/user/menu.store';
import { AccessKeyEnum } from '@/core/models/permission.model';
import { CommonModule } from '@angular/common';
import { Component, effect, inject, OnInit } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, ValidatorFn, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';

import { CountryISO, NgxMaterialIntlTelInputComponent } from 'ngx-material-intl-tel-input';
import { toIntlPhone } from '@/shared/utils/phone';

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

import { Skeleton } from 'primeng/skeleton';
import { ToolbarModule } from 'primeng/toolbar';

import { tap, timer } from 'rxjs';
import { MasterDataStore } from '@/store/master/master-data.store';

import { optionValidator } from '@/shared/validators/option.validator';
import { ApiResponse } from '@/store/master/master.interface';
import { ConstructionStatusOptions, FacingOptions, LandOwnershipOptions, NumericOptions, OptionItem, OwnershipOptions, PurposeEnum, PurposeOptions, ReferrerTypeOptions, RegistrationStatusOptions } from '@/product/models/product.model';
import { MessageService } from 'primeng/api';
import { propertyTypeNamePipe } from '@/shared/pipes/property-type-name.pipe';
import { InputNumberModule } from 'primeng/inputnumber';
import { ClientTypeEnum, Lead, LeadRequest, LeadUpdateRequest } from '@/lead-management/models/lead.model';
import { LeadService } from '@/lead-management/services/lead.service';
import { LeadSourceStore } from '@/store/lead/lead-source.store';
import { UsersStore } from '@/store/user/users.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { DialogModule } from 'primeng/dialog';
import { DepartmentEnum } from '@/shared/constants/util.constant';

@Component({
    selector: 'app-add-lead',
    imports: [
        CommonModule,
        FormsModule,
        ReactiveFormsModule,
        RouterModule,

        NgxMaterialIntlTelInputComponent,
        // PrimeNG
        ToggleSwitch,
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
        Skeleton,
        DialogModule,

        propertyTypeNamePipe
    ],
    templateUrl: './add-lead.html',
    styleUrl: './add-lead.scss'
})
export class AddLead implements OnInit {
    private readonly menuStore = inject(MenuStore);
    masterDataStore = inject(MasterDataStore);
    leadSourceStore = inject(LeadSourceStore);
    private usersStore = inject(UsersStore);
    private userRoleStore = inject(UserRoleStore);
    private route = inject(ActivatedRoute);

    // Dropdown options
    referrerType = ReferrerTypeOptions;
    constructionStatus = ConstructionStatusOptions;
    registrationStatus = RegistrationStatusOptions;
    purposes = PurposeOptions.filter((o) => this.menuStore.allowsPurpose(o.value)); // only the role's business lines
    numericOptions = NumericOptions;
    facingOptions = FacingOptions;
    ownershipOptions = OwnershipOptions;
    landOwnershipOptions = LandOwnershipOptions;

    purposeEnum = PurposeEnum;

    propertyCategories: { id: number; name: string }[] = [];
    propertyGroupedTypes: { [key: number]: { label: string; value: number }[] } = {};

    preferredCountries: CountryISO[] = [CountryISO.Bangladesh, CountryISO.India, CountryISO.UnitedStates];
    selectedCountry = CountryISO.Bangladesh;

    selectedCategoryId = 1;

    cities: OptionItem[] = [];
    areas: OptionItem[] = [];
    zones: OptionItem[] = [];
    measurementUnits: OptionItem[] = [];
    propertyTypes: OptionItem[] = [];
    developerCompanies: OptionItem[] = [];
    leadSource: OptionItem[] = [];

    leadForm: FormGroup = new FormGroup({});

    // Form control references will be created dynamically
    idControl!: AbstractControl;
    leadSourceControl!: AbstractControl;
    affiliateNameControl!: AbstractControl;
    affiliatePhoneControl!: AbstractControl;
    clientNameControl!: AbstractControl;
    clientPhoneControl!: AbstractControl;
    clientOccupationControl!: AbstractControl;
    purposeControl!: AbstractControl;
    productTypeControl!: AbstractControl;
    propertyTypeIdControl!: AbstractControl;
    cityIdControl!: AbstractControl;
    areaIdControl!: AbstractControl;
    zoneControl!: AbstractControl;
    minSizeControl!: AbstractControl;
    maxSizeControl!: AbstractControl;
    measurementUnitIdControl!: AbstractControl;
    minBudgetControl!: AbstractControl;
    maxBudgetControl!: AbstractControl;
    facingControl!: AbstractControl;
    bedRoomControl!: AbstractControl;
    bathRoomControl!: AbstractControl;
    servantRoomControl!: AbstractControl;
    servantBathControl!: AbstractControl;
    balconyControl!: AbstractControl;
    parkingControl!: AbstractControl;
    titasGasControl!: AbstractControl;
    constructionStatusControl!: AbstractControl;
    familyMemberControl!: AbstractControl;
    timeOfRentControl!: AbstractControl;
    isBachelorControl!: AbstractControl;
    remarksControl!: AbstractControl;

    baseValidators = [Validators.minLength(3), Validators.maxLength(500)];

    formSubmitted = false;
    isLoading = false;

    constructor(
        private fb: FormBuilder,
        private messageService: MessageService,
        private readonly leadService: LeadService
    ) {
        this.leadSourceStore.load();
        this.usersStore.load();
        this.userRoleStore.load();
        this.initForm();

        effect(() => {
            this.leadSource = this.leadSourceStore.leadSources().map((s) => ({ label: s.name, value: s.id.toString() }));
            this.buildOptions();
        });
    }

    ngOnInit(): void {
        this.route.data.subscribe((activeRoute) => {
            console.log('lead :', activeRoute);

            if (activeRoute?.['data']) {
                this.patchLeadForm(activeRoute?.['data']);
            }
        });

        // this.servantRoomControl.valueChanges
        //   .pipe(
        //     tap((selectValue: boolean) => {
        //       if (selectValue == false) {
        //         this.servantBathControl.setValue(false);
        //       }
        //     })
        //   )
        //   .subscribe();
    }

    // ---- assign right after creating a lead (optional, can be skipped) ----------------------------
    assignDialogVisible = false;
    newLeadId: number | null = null;
    assignBranchId: string | null = null;
    assignSellerId: string | null = null;
    assignRemarks = '';
    isAssigning = false;
    assignTouched = false;

    get assignBranchOptions() {
        return this.masterDataStore.items().branches.map((b) => ({ label: b.name!, value: b.id.toString() }));
    }

    get assignSellerOptions() {
        const branch = this.assignBranchId;
        if (!branch) return [];
        return this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => r.branchId?.toString() == branch && this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor)))
            .map((u) => ({ label: u.user.name, value: u.user.id.toString() }));
    }

    /** A sales advisor creating a lead is assigned to it automatically, so there is nothing to ask. */
    private get creatorIsSalesAdvisor(): boolean {
        return this.menuStore.inPool(AccessKeyEnum.PoolSalesAdvisor);
    }

    private offerAssign(leadId: number | undefined) {
        if (!leadId || this.creatorIsSalesAdvisor) return;
        this.newLeadId = leadId;
        this.assignBranchId = this.userRoleStore.roles()?.[0]?.branchId?.toString() ?? null;
        this.assignSellerId = null;
        this.assignRemarks = '';
        this.assignTouched = false;
        this.assignDialogVisible = true;
    }

    onAssignBranchChange() {
        this.assignSellerId = null;
    }

    skipAssign() {
        this.assignDialogVisible = false;
        this.messageService.add({ severity: 'info', summary: 'Not assigned', detail: 'The lead was saved without a seller. You can assign it later from Manage Leads.' });
    }

    confirmAssign() {
        this.assignTouched = true;
        if (!this.newLeadId || !this.assignBranchId || !this.assignSellerId) return;

        this.isAssigning = true;
        this.leadService.assign({ leadIds: [this.newLeadId], assign_to: +this.assignSellerId, remarks: this.assignRemarks?.trim() || undefined }).subscribe({
            next: (res: any) => {
                this.isAssigning = false;
                if (res?.success) {
                    const name = this.assignSellerOptions.find((s) => s.value === this.assignSellerId)?.label ?? 'the seller';
                    this.assignDialogVisible = false;
                    this.messageService.add({ severity: 'success', summary: 'Assigned', detail: `Lead assigned to ${name}` });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res?.message || 'Could not assign the lead' });
                }
            },
            error: (err) => {
                this.isAssigning = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Could not assign the lead' });
            }
        });
    }

    onSubmit() {
        this.formSubmitted = true;
        this.isLoading = true;

        if (this.leadForm.invalid) {
            timer(300).subscribe(() => (this.isLoading = false));
            return;
        }

        // ✅ getRawValue includes disabled controls
        const raw = this.leadForm.getRawValue();
        console.log('raw :', raw);

        const payload: LeadRequest = {
            client_type: ClientTypeEnum.Individual, // or based on your logic
            source_id: raw.leadSource,
            affiliate_name: raw.affiliateName,
            affiliate_phone: raw.affiliatePhone,
            comment: raw.remarks,

            client_information: {
                full_name: raw.clientName,
                phone: raw.clientPhone,
                occupation: raw.clientOccupation
            },

            client_requirement: {
                purpose: Number(raw.purpose),
                product_type: Number(raw.productType),
                property_type_id: raw.propertyTypeId,
                city_id: raw.cityId ?? '1',
                area_id: raw.areaId,
                zone: raw.zone,
                min_size: raw.minSize.toString(),
                max_size: raw.maxSize?.toString(),
                measurement_unit_id: raw.measurementUnitId,
                facing: raw.facing,
                min_budget: raw.minBudget?.toString(),
                max_budget: raw.maxBudget?.toString(),
                bed_room: raw.bedRoom,
                bath_room: raw.bathRoom,
                balcony: raw.balcony,
                parking: raw.parking,
                servant_room: raw.servantRoom,
                servant_bath: raw.servantBath,
                titas_gas: raw.titasGas,
                construction_status: Number(raw.constructionStatus),
                family_member: raw.familyMember?.toString(),
                time_of_rent: Number(raw.timeOfRent),
                is_bachelor: raw.isBachelor
            }
        };

        if (raw.id) {
            this.leadService.update({ ...payload, id: raw.id }).subscribe({
                next: (res: ApiResponse<any>) => {
                    if (res.success) {
                        this.messageService.add({
                            severity: 'success',
                            summary: 'Success',
                            detail: 'Lead update successfully'
                        });
                        this.leadForm.reset();

                        this.areas = this.masterDataStore
                            .items()
                            .areas.filter((a) => a.cityId.toString() == '1')
                            .map((area) => ({ label: area.name, value: area.id.toString() }));
                    } else {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Error',
                            detail: res.data || 'Action failed'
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
        } else {
            this.leadService.add(payload).subscribe({
                next: (res: ApiResponse<any>) => {
                    if (res.success) {
                        this.messageService.add({
                            severity: 'success',
                            summary: 'Success',
                            detail: 'Lead added successfully'
                        });
                        this.leadForm.reset();
                        this.offerAssign(res.data?.id);

                        this.areas = this.masterDataStore
                            .items()
                            .areas.filter((a) => a.cityId.toString() == '1')
                            .map((area) => ({ label: area.name, value: area.id.toString() }));
                    } else {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Error',
                            detail: res.data || 'Action failed'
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
    }

    isInvalid(controlName: string) {
        const control = this.leadForm.get(controlName);
        return control?.invalid && (control.touched || this.formSubmitted);
    }

    private buildOptions(): void {
        const measurementUnits = this.masterDataStore.items().measurementUnits;

        this.areas = this.masterDataStore
            .items()
            .areas.filter((a) => a.cityId.toString() == '1')
            .map((area) => ({ label: area.name, value: area.id.toString() }));

        this.purposeControl.valueChanges
            .pipe(
                tap((selectValue: string) => {
                    selectValue == this.purposeEnum.Land
                        ? this.leadForm.patchValue({
                              measurementUnitId: measurementUnits.filter((m) => m.isDefault && m.forLand)[0].id.toString()
                          })
                        : this.leadForm.patchValue({
                              measurementUnitId: measurementUnits.filter((m) => m.isDefault && !m.forLand)[0].id.toString()
                          });

                    this.buildPropertyType(selectValue);
                })
            )
            .subscribe();

        this.leadForm.patchValue({ landMouUnitId: measurementUnits.filter((m) => m.isDefault && m.forLand)[0].id.toString() });
        this.cities = this.masterDataStore.items().cities.map((city) => ({ label: city.name, value: city.id.toString() }));

        this.cityIdControl.valueChanges
            .pipe(
                tap((selectValue: string) => {
                    this.areas = this.masterDataStore
                        .items()
                        .areas.filter((a) => a.cityId.toString() == selectValue)
                        .map((area) => ({ label: area.name, value: area.id.toString() }));
                })
            )
            .subscribe();

        this.areaIdControl.valueChanges
            .pipe(
                tap((selectValue: string) => {
                    this.zones = this.masterDataStore
                        .items()
                        .zones.filter((zone) => zone.areaId.toString() == selectValue)
                        .map((z) => ({ label: z.name, value: z.id.toString() }));
                })
            )
            .subscribe();

        this.measurementUnits = this.masterDataStore.items().measurementUnits.map((u) => {
            if (u.isDefault && !u.forLand && this.purposeControl.value != this.purposeEnum.Land) {
                this.leadForm.patchValue({ measurementUnitId: u.id.toString() });
            }

            return { label: u.name, value: u.id.toString() };
        });

        this.buildPropertyType(this.purposeControl.value);
    }

    private patchLeadForm(lead: Lead): void {
        console.log('lead :', lead);
        this.selectedCategoryId = lead.clientRequirement.propertyCategory;

        this.leadForm.patchValue({
            // Lead level
            id: lead.id,
            leadSource: lead.sourceId.toString() ?? null,
            affiliateName: lead.affiliateName ?? null,
            affiliatePhone: toIntlPhone(lead.affiliatePhone),
            remarks: lead.comment ?? null,

            // Client Information
            clientName: lead.clientInformation?.fullName ?? null,
            clientPhone: toIntlPhone(lead.clientInformation?.phone),
            clientOccupation: lead.clientInformation?.occupation ?? null,

            // Requirement
            purpose: lead.clientRequirement?.purpose.toString() ?? PurposeEnum.Sell,
            productType: lead.clientRequirement?.productType?.toString() ?? '1',
            propertyTypeId: lead.clientRequirement?.propertyTypeId ?? null,
            cityId: lead.clientRequirement?.cityId?.toString() ?? '1',
            areaId: lead.clientRequirement?.areaId.toString() ?? null,
            zone: lead.clientRequirement?.zone ?? null,

            minSize: lead.clientRequirement?.minSize ?? null,
            maxSize: lead.clientRequirement?.maxSize ?? null,
            measurementUnitId: lead.clientRequirement?.measurementUnitId ?? null,

            minBudget: lead.clientRequirement?.minBudget ?? null,
            maxBudget: lead.clientRequirement?.maxBudget ?? null,

            facing: lead.clientRequirement?.facing ?? null,
            bedRoom: lead.clientRequirement?.bedRoom ?? null,
            bathRoom: lead.clientRequirement?.bathRoom ?? null,
            servantRoom: lead.clientRequirement?.servantRoom ?? null,
            servantBath: lead.clientRequirement?.servantBath ?? null,
            balcony: lead.clientRequirement?.balcony ?? null,
            parking: lead.clientRequirement?.parking ?? null,
            titasGas: lead.clientRequirement?.titasGas ?? null,
            constructionStatus: lead.clientRequirement?.constructionStatus?.toString() ?? null,
            familyMember: lead.clientRequirement?.familyMember ?? null,
            timeOfRent: lead.clientRequirement?.timeOfRent ? new Date(Number(lead.clientRequirement?.timeOfRent)) : null,
            isBachelor: lead.clientRequirement?.isBachelor ?? null
        });

        // 🔒 Disabled controls must be patched separately
        this.leadForm.get('cityId')?.setValue(lead.clientRequirement?.cityId?.toString() ?? '1');

        this.leadForm.get('measurementUnitId')?.setValue(lead.clientRequirement?.measurementUnitId ?? null);

        // Optional: reset dirty state for edit mode
        this.leadForm.markAsPristine();
    }

    /** Private method to create form and assign control references */
    private initForm(): void {
        this.leadForm = this.fb.group({
            id: [null],
            leadSource: [null, [Validators.required]],
            affiliateName: [null],
            affiliatePhone: [null],
            clientName: [null, [Validators.required, ...this.baseValidators]],
            clientPhone: [null, [Validators.required]],
            clientOccupation: [null],
            purpose: [((this.menuStore.allowedPurposes()[0] as PurposeEnum | undefined) ?? PurposeEnum.Sell), [Validators.required, optionValidator(this.purposes)]],
            productType: ['1'],
            propertyTypeId: [null, [Validators.required]],
            cityId: [{ value: '1', disabled: true }, [Validators.required]],
            areaId: [null, [Validators.required]],
            zone: [null, [Validators.required]],
            minSize: [null, [Validators.required]],
            maxSize: [null],
            measurementUnitId: [{ value: null, disabled: true }, [Validators.required]],
            minBudget: [null],
            maxBudget: [null],
            facing: [null],
            bedRoom: [null],
            bathRoom: [null],
            servantRoom: [null],
            servantBath: [null],
            balcony: [null],
            parking: [null],
            titasGas: [null],
            constructionStatus: [null],
            familyMember: [null],
            timeOfRent: [null],
            isBachelor: [null],
            remarks: [null]
        });

        this.assignControlReferences();
    }

    /** Private method to dynamically assign AbstractControl references */
    private assignControlReferences(): void {
        Object.keys(this.leadForm.controls).forEach((key) => {
            (this as any)[`${key}Control`] = this.leadForm.get(key) as AbstractControl;
        });
    }

    private buildPropertyType(purpose: string): void {
        const propertyTypes = purpose == this.purposeEnum.Land ? this.masterDataStore.items().propertyTypes.filter((p) => p.isLand) : this.masterDataStore.items().propertyTypes.filter((p) => !p.isLand);

        // build categories dynamically from enum values
        const categoryMap: Record<number, string> = {
            1: 'Residential',
            2: 'Commercial'
        };

        this.propertyCategories = Object.values(
            propertyTypes.reduce(
                (acc, p) => {
                    acc[p.propertyCategory] = {
                        id: p.propertyCategory,
                        name: categoryMap[p.propertyCategory]
                    };
                    return acc;
                },
                {} as Record<number, { id: number; name: string }>
            )
        );

        // group property types by category
        this.propertyCategories.forEach((cat) => {
            this.propertyGroupedTypes[cat.id] = propertyTypes.filter((p) => p.propertyCategory === cat.id).map((p) => ({ label: p.name, value: p.id }));
        });
    }
}
