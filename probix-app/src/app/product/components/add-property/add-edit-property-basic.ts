import { AccessKeyEnum } from '@/core/models/permission.model';
import { FacingPicker } from '@/shared/components/facing-picker/facing-picker';
import { CommonModule } from '@angular/common';
import { Component, effect, inject, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, ValidatorFn, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';

import { CountryISO, NgxMaterialIntlTelInputComponent } from 'ngx-material-intl-tel-input';
import { toIntlPhone } from '@/shared/utils/phone';
import { TagModule } from 'primeng/tag';
import { TableModule } from 'primeng/table';
import { PhoneMatch } from '@/product/models/product.model';

import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { MultiSelectModule } from 'primeng/multiselect';
import { SelectModule } from 'primeng/select';
import { DialogModule } from 'primeng/dialog';
import { SelectButtonModule } from 'primeng/selectbutton';
import { SliderModule } from 'primeng/slider';
import { TabsModule } from 'primeng/tabs';
import { ToggleSwitch } from 'primeng/toggleswitch';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';

import { Skeleton } from 'primeng/skeleton';
import { ToolbarModule } from 'primeng/toolbar';

import { debounceTime, merge, Subject, takeUntil, tap, timer } from 'rxjs';
import { MasterDataStore } from '@/store/master/master-data.store';

import { ProductService } from '@/product/services/product.service';
import { SubmissionService } from '@/product/services/submission.service';

import { optionValidator } from '@/shared/validators/option.validator';
import { ApiResponse } from '@/store/master/master.interface';
import {
    ConstructionStatusOptions,
    FacingOptions,
    LandOwnershipOptions,
    NumericOptions,
    OptionItem,
    Options,
    OwnershipOptions,
    ProductFormValue,
    PurposeEnum,
    PurposeOptions,
    ReferrerTypeOptions,
    RegistrationStatusOptions
} from '@/product/models/product.model';
import { MessageService } from 'primeng/api';
import { propertyTypeNamePipe } from '@/shared/pipes/property-type-name.pipe';
import { MouShortNamePipe } from '@/shared/pipes/mou-short-name.pipe';
import { InputNumberModule } from 'primeng/inputnumber';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoles } from '@/auth/auth.model';
import { DeveloperCompanyComponent } from '@/pages/master/developer-company/developer-company.component';

@Component({
    selector: 'app-add-edit-property-basic',
    imports: [
        CommonModule,
        FormsModule,
        ReactiveFormsModule,
        RouterModule,

        FacingPicker,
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
        TagModule,
        TableModule,

        propertyTypeNamePipe,
        MouShortNamePipe,
        DialogModule,
        DeveloperCompanyComponent
    ],
    templateUrl: './add-edit-property-basic.html',
    styleUrl: './add-edit-property-basic.scss'
})
export class AddEditPropertyBasic implements OnInit, OnDestroy {
    masterDataStore = inject(MasterDataStore); // ✅ inject your signalStore
    userRoleStore = inject(UserRoleStore);
    usersStore = inject(UsersStore);
    menuStore = inject(MenuStore);
    route = inject(ActivatedRoute);
    router = inject(Router);

    // Dropdown options
    referrerType = ReferrerTypeOptions;
    constructionStatus = ConstructionStatusOptions;
    registrationStatus = RegistrationStatusOptions;
    purposes = PurposeOptions.filter((o) => this.menuStore.allowsPurpose(o.value)); // only the role's business lines
    numericOptions = NumericOptions;
    unitPerFloorOptions = Options;
    facingOptions = FacingOptions;
    ownershipOptions = OwnershipOptions;
    landOwnershipOptions = LandOwnershipOptions;

    purposeEnum = PurposeEnum;

    propertyCategories: { id: number; name: string }[] = [];
    propertyGroupedTypes: { [key: number]: { label: string; value: number }[] } = {};

    preferredCountries: CountryISO[] = [CountryISO.Bangladesh, CountryISO.India, CountryISO.UnitedStates];
    selectedCountry = CountryISO.Bangladesh;

    cities: OptionItem[] = [];
    areas: OptionItem[] = [];
    zones: OptionItem[] = [];
    measurementUnits: OptionItem[] = [];
    propertyTypes: OptionItem[] = [];
    developerCompanies: OptionItem[] = [];
    productPersonOptions: OptionItem[] = [];

    dcForm: FormGroup = new FormGroup({});

    // Form control references will be created dynamically
    referrerControl!: AbstractControl;
    referrerNameControl!: AbstractControl;
    referrerPhoneControl!: AbstractControl;
    sellerNameControl!: AbstractControl;
    sellerPhoneControl!: AbstractControl;
    purposeControl!: AbstractControl;
    productTypeControl!: AbstractControl;
    propertyTypeIdControl!: AbstractControl;
    cityIdControl!: AbstractControl;
    areaIdControl!: AbstractControl;
    zoneIdControl!: AbstractControl;
    roadControl!: AbstractControl;
    houseNoControl!: AbstractControl;
    askingPriceControl!: AbstractControl;
    serviceChargeControl!: AbstractControl;
    sizeControl!: AbstractControl;
    measurementUnitIdControl!: AbstractControl;
    landSizeControl!: AbstractControl;
    landMouUnitIdControl!: AbstractControl;
    facingControl!: AbstractControl;
    roadSizeControl!: AbstractControl;
    bedRoomControl!: AbstractControl;
    bathRoomControl!: AbstractControl;
    servantRoomControl!: AbstractControl;
    servantBathControl!: AbstractControl;
    balconyControl!: AbstractControl;
    parkingControl!: AbstractControl;
    noOfElevatorControl!: AbstractControl;
    electricityBackupControl!: AbstractControl;
    titasGasControl!: AbstractControl;
    buildingStoriedControl!: AbstractControl;
    unitPerFloorControl!: AbstractControl;
    availableFloorControl!: AbstractControl;
    availableUnitControl!: AbstractControl;
    ownershipTypeControl!: AbstractControl;
    developerIdControl!: AbstractControl;
    handoverYearControl!: AbstractControl;
    constructionStatusControl!: AbstractControl;
    isOccupiedControl!: AbstractControl;
    registrationStatusControl!: AbstractControl;
    timeOfRentControl!: AbstractControl;
    remarksControl!: AbstractControl;
    productPersonControl!: AbstractControl;

    baseValidators = [Validators.minLength(3), Validators.maxLength(500)];

    users: UserRoles[] = [];

    formSubmitted = false;
    isLoading = false;
    propertyId: number | null = null;
    pageTitle = 'DC Form';
    displayDeveloperDialog = false;
    private destroy$ = new Subject<void>();

    /** Public submission this form was opened from (pre-filled; saving converts it). */
    submissionId: number | null = null;
    submissionCode: string | null = null;
    submissionLoading = false;
    private publicDescription: string | null = null;

    returnUrl: string | null = null;
    returnPage: number = 0;
    returnStatus: number | null = null;
    /** Sell/Rent/Land tab, DC-person filter and search text of the list we came from. */
    returnPurpose: string | null = null;
    returnDc: string | null = null;
    returnSearch: string | null = null;

    // ---------------------------------------------------------------- same phone on other listings
    /** Listings that already use the referrer or seller phone, found when the phone field loses focus. */
    phoneMatches: PhoneMatch[] = [];
    phoneChecking = false;
    showMatchesDialog = false;
    /** The data collector checked those listings and says this is a different product. */
    dupConfirmed = false;
    dupNote = '';
    private lastPhoneKey = '';
    /** Phones as loaded in edit mode: a confirmation is only needed when they are changed. */
    private originalPhones: { referrer: string; seller: string } | null = null;

    private digits(v: unknown): string {
        const d = String(v ?? '').replace(/\D/g, '');
        return d.length >= 10 ? d.slice(-10) : '';
    }

    /** Same product on the same phone: saving is blocked. Land may share phones, so it never blocks. */
    get sameProductMatch(): PhoneMatch | undefined {
        return this.purposeControl?.value === this.purposeEnum.Land ? undefined : this.phoneMatches.find((m) => m.sameProduct);
    }

    /** A different product on a phone already used: the data collector has to confirm it with a reason. */
    get needsDuplicateConfirmation(): boolean {
        if (this.purposeControl?.value === this.purposeEnum.Land || this.phoneMatches.length === 0 || this.sameProductMatch) return false;
        if (!this.propertyId || !this.originalPhones) return true;
        const changed = this.digits(this.sellerPhoneControl?.value) !== this.originalPhones.seller || this.digits(this.referrerPhoneControl?.value) !== this.originalPhones.referrer;
        return changed;
    }

    get duplicateConfirmed(): boolean {
        return this.dupConfirmed && this.dupNote.trim().length >= 5;
    }

    /** Runs when a phone field loses focus (and again when the product details change, so the "same product" flags stay right). */
    checkPhones(force = false): void {
        const referrerPhone = this.digits(this.referrerPhoneControl?.value) ? String(this.referrerPhoneControl.value) : null;
        const sellerPhone = this.digits(this.sellerPhoneControl?.value) ? String(this.sellerPhoneControl.value) : null;
        const v = this.dcForm.getRawValue();
        const key = [referrerPhone, sellerPhone, v.purpose, v.propertyTypeId, v.areaId, v.road, v.houseNo].join('|');
        if (!force && key === this.lastPhoneKey) return;
        this.lastPhoneKey = key;

        if (!referrerPhone && !sellerPhone) {
            this.phoneMatches = [];
            return;
        }
        this.phoneChecking = true;
        this.productService
            .checkPhone({ referrerPhone, sellerPhone, excludeId: this.propertyId, purpose: v.purpose, propertyTypeId: v.propertyTypeId, areaId: v.areaId, road: v.road, houseNo: v.houseNo })
            .subscribe({
                next: (res) => {
                    this.phoneMatches = res.success && res.data ? res.data : [];
                    if (this.phoneMatches.length === 0) {
                        this.dupConfirmed = false;
                        this.dupNote = '';
                    }
                    this.phoneChecking = false;
                },
                error: () => {
                    // the server still checks on save, so a failed lookup must not block typing
                    this.phoneChecking = false;
                }
            });
    }

    statusLabel(status: string): string {
        return status.replace(/([a-z])([A-Z])/g, '$1 $2');
    }

    statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
        if (status === 'RejectListing' || status === 'RejectOnboard') return 'danger';
        if (status === 'ApproveOnboard' || status === 'SoldOut') return 'success';
        if (status === 'DataCollect') return 'secondary';
        return 'info';
    }

    purposeLabel(purpose: number): string {
        return purpose === 1 ? 'Sell' : purpose === 2 ? 'Rent' : 'Land';
    }

    constructor(
        private fb: FormBuilder,
        private messageService: MessageService,
        private readonly productService: ProductService,
        private readonly submissionService: SubmissionService
    ) {
        this.userRoleStore.load();
        this.menuStore.load();
        this.usersStore.load();

        effect(() => {
            this.buildOptions();

            const users = this.usersStore.users().filter((u) => u.user?.isActive !== false);
            this.users = users;

            if (users) {
                this.productPersonOptions = users
                    .filter((u) => u.roles.find((r) => r.branchId == this.userRoleStore.roles()[0].branchId && this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolProductAdvisor)))
                    .map((u) => ({
                        label: u.user.name,
                        value: u.user.id.toString()
                    }));
            }
        });
    }

    ngOnInit(): void {
        this.initForm();
        this.setupFormSubscriptions();

        this.propertyId = this.route.snapshot.paramMap.get('id') ? Number(this.route.snapshot.paramMap.get('id')) : null;
        if (this.propertyId) {
            this.pageTitle = 'Edit DC Form';
            this.loadPropertyData(this.propertyId);
        }

        const queryParams = this.route.snapshot.queryParams;
        const fromSubmission = Number(queryParams['fromSubmission']);
        if (!this.propertyId && fromSubmission) this.loadFromSubmission(fromSubmission);
        this.returnUrl = queryParams['returnUrl'] ?? null;
        this.returnPage = queryParams['page'] != null ? Number(queryParams['page']) : 0;
        this.returnStatus = queryParams['status'] != null ? Number(queryParams['status']) : null;
        this.returnPurpose = queryParams['rp'] ?? null;
        this.returnDc = queryParams['rdc'] ?? null;
        this.returnSearch = queryParams['rq'] ?? null;
    }

    ngOnDestroy(): void {
        this.destroy$.next();
        this.destroy$.complete();
    }

    /** Set up all reactive form subscriptions once — never inside effect() */
    private setupFormSubscriptions(): void {
        // Product details decide whether a listing on the same phone is the same product: refresh the flags (only once a phone matched)
        merge(this.purposeControl.valueChanges, this.propertyTypeIdControl.valueChanges, this.areaIdControl.valueChanges, this.roadControl.valueChanges, this.houseNoControl.valueChanges)
            .pipe(debounceTime(600), takeUntil(this.destroy$))
            .subscribe(() => {
                if (this.phoneMatches.length > 0) this.checkPhones();
            });

        // Referrer → toggle required validators on referrer name / seller name
        this.referrerControl.valueChanges
            .pipe(
                takeUntil(this.destroy$),
                tap((selectValue: string) => {
                    const referrerNameValidators = selectValue ? [...this.baseValidators, Validators.required] : this.baseValidators;
                    this.setValidators(this.referrerNameControl, referrerNameValidators);

                    const sellerNameValidators = selectValue ? this.baseValidators : [...this.baseValidators, Validators.required];
                    this.setValidators(this.sellerNameControl, sellerNameValidators);

                    this.referrerPhoneControl.markAsDirty();
                    this.sellerPhoneControl.markAsDirty();
                })
            )
            .subscribe();

        // Purpose → update validators, rebuild property types, reset defaults (add mode only)
        this.purposeControl.valueChanges
            .pipe(
                takeUntil(this.destroy$),
                tap((selectValue: string) => {
                    const measurementUnits = this.masterDataStore.items().measurementUnits;

                    if (selectValue === this.purposeEnum.Land) {
                        this.dcForm.patchValue(
                            {
                                bedRoom: null,
                                bathRoom: null,
                                servantRoom: null,
                                servantBath: null,
                                balcony: null,
                                parking: null,
                                titasGas: null,
                                buildingStoried: null,
                                measurementUnitId: null
                            },
                            { emitEvent: false }
                        );
                    } else if (!this.propertyId) {
                        // Only reset to defaults when ADDING a new property
                        this.dcForm.patchValue(
                            {
                                bedRoom: '3',
                                bathRoom: '3',
                                servantRoom: false,
                                servantBath: false,
                                balcony: '3',
                                parking: '1',
                                titasGas: false,
                                buildingStoried: 'G+ ',
                                measurementUnitId: measurementUnits.find((m) => m.isDefault && !m.forLand)?.id.toString() ?? null
                            },
                            { emitEvent: false }
                        );
                    }

                    const validators = selectValue === this.purposeEnum.Land ? [] : [Validators.required];
                    this.setValidators(this.sizeControl, validators);
                    this.setValidators(this.measurementUnitIdControl, validators);
                    this.setValidators(this.bedRoomControl, validators);
                    this.setValidators(this.bathRoomControl, validators);
                    this.setValidators(this.servantRoomControl, validators);
                    this.setValidators(this.servantBathControl, validators);
                    this.setValidators(this.balconyControl, validators);
                    this.setValidators(this.parkingControl, validators);
                    this.setValidators(this.titasGasControl, validators);
                    this.setValidators(this.buildingStoriedControl, validators);
                    this.setValidators(this.unitPerFloorControl, validators);
                    this.setValidators(this.availableFloorControl, validators);
                    this.setValidators(this.availableUnitControl, validators);
                    this.setValidators(this.ownershipTypeControl, validators);
                    this.setValidators(this.constructionStatusControl, validators);

                    this.buildPropertyType(selectValue);
                })
            )
            .subscribe();

        // City → repopulate areas
        this.cityIdControl.valueChanges
            .pipe(
                takeUntil(this.destroy$),
                tap((selectValue: string) => {
                    this.areas = this.masterDataStore
                        .items()
                        .areas.filter((a) => a.cityId.toString() === selectValue)
                        .map((area) => ({ label: area.name, value: area.id.toString() }));
                })
            )
            .subscribe();

        // Area → repopulate zones AND reset zone selection
        this.areaIdControl.valueChanges
            .pipe(
                takeUntil(this.destroy$),
                tap((selectValue: string) => {
                    this.zones = this.masterDataStore
                        .items()
                        .zones.filter((zone) => zone.areaId.toString() === selectValue)
                        .map((z) => ({ label: z.name, value: z.id.toString() }));
                    // Clear stale zone value whenever area changes
                    this.zoneIdControl.setValue(null, { emitEvent: false });
                })
            )
            .subscribe();
    }

    /**
     * Pre-fills the form from a public submission so staff never retype what the owner already told us.
     * Values come from the backend mapper (GET property-submissions/{id}/prefill), the single source of truth.
     * Validation is unchanged: staff still complete the fields only they can know (zone, road, house no., product person).
     */
    private loadFromSubmission(id: number) {
        this.submissionLoading = true;
        this.submissionService.prefill(id).subscribe({
            next: (res) => {
                this.submissionLoading = false;
                if (!res.success || !res.data) {
                    this.messageService.add({ severity: 'error', summary: 'Cannot convert', detail: res.message || 'This submission cannot be converted.' });
                    this.router.navigate(['/product/submissions']);
                    return;
                }
                const p = res.data;
                this.submissionId = id;
                this.submissionCode = (p['remarks'] as string)?.match(/PS-[A-Z0-9]+/)?.[0] ?? null;
                this.publicDescription = p['public_description'] ?? null;
                const str = (v: unknown) => (v === null || v === undefined || v === '' ? null : String(v));

                // Purpose first: its change handler resets purpose-dependent defaults, then we layer the owner's values on top.
                this.dcForm.patchValue({ purpose: str(p['purpose']) ?? this.purposeEnum.Sell });
                setTimeout(() => {
                    const patch: Record<string, unknown> = {
                        sellerName: p['seller_name'],
                        sellerPhone: toIntlPhone(p['seller_phone'] as string | null | undefined),
                        propertyTypeId: p['property_type_id'] ?? null,
                        cityId: str(p['city_id']) ?? '1',
                        remarks: p['remarks']
                    };
                    const optional: [string, string][] = [
                        ['askingPrice', 'asking_price'], ['size', 'size'], ['landSize', 'land_size'], ['facing', 'facing'], ['bedRoom', 'bed_room'], ['bathRoom', 'bath_room'],
                        ['balcony', 'balcony'], ['parking', 'parking'], ['availableFloor', 'available_floor'], ['ownershipType', 'ownership_type'], ['constructionStatus', 'construction_status']
                    ];
                    for (const [ctl, key] of optional) {
                        if (p[key] !== null && p[key] !== undefined && p[key] !== '') patch[ctl] = ctl === 'ownershipType' || ctl === 'constructionStatus' ? String(p[key]) : p[key];
                    }
                    for (const [ctl, key] of [['measurementUnitId', 'measurement_unit_id'], ['landMouUnitId', 'land_mou_unit_id']] as const) {
                        if (p[key]) patch[ctl] = String(p[key]);
                    }
                    // The product person the call center chose, when they are in this branch's list.
                    const pp = str(p['product_person_id']);
                    if (pp && this.productPersonOptions.some((o) => o.value === pp)) patch['productPerson'] = pp;
                    if (p['titas_gas'] !== null && p['titas_gas'] !== undefined) patch['titasGas'] = p['titas_gas'];
                    if (p['electricity_backup'] !== null && p['electricity_backup'] !== undefined) patch['electricityBackup'] = p['electricity_backup'];
                    this.dcForm.patchValue(patch);
                    // Area after city so the area list is populated; the area handler clears zone, which staff pick next.
                    if (p['area_id']) this.dcForm.patchValue({ areaId: String(p['area_id']) });
                }, 150);
            },
            error: (err) => {
                this.submissionLoading = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err?.status === 403 ? "You don't have permission to convert public submissions." : err?.error?.message || 'Could not load the submission.' });
                this.router.navigate(['/product/submissions']);
            }
        });
    }

    loadPropertyData(id: number) {
        this.isLoading = true;
        this.productService.getBasicInfo(id).subscribe({
            next: (res: any) => {
                if (res.success && res.data) {
                    const p = res.data.property || res.data;
                    this.patchForm(p);
                }
                this.isLoading = false;
            },
            error: () => {
                this.isLoading = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load property.' });
            }
        });
    }

    patchForm(p: any) {
        console.log(p);
        this.dcForm.patchValue({ purpose: p.purpose ? p.purpose.toString() : this.purposeEnum.Sell });

        setTimeout(() => {
            this.dcForm.patchValue({
                referrer: p.referrer ? p.referrer.toString() : null,
                referrerName: p.referrerName,
                referrerPhone: toIntlPhone(p.referrerPhone),
                sellerName: p.sellerName,
                sellerPhone: toIntlPhone(p.sellerPhone),
                productType: p.productType ? p.productType.toString() : '1',
                propertyTypeId: p.propertyTypeId,
                cityId: p.cityId ? p.cityId.toString() : '1',
                areaId: p.areaId ? p.areaId.toString() : null,
                zoneId: p.zoneId ? p.zoneId.toString() : null,
                road: p.road,
                houseNo: p.houseNo,
                askingPrice: p.askingPrice,
                serviceCharge: p.serviceCharge,
                size: p.size,
                measurementUnitId: p.measurementUnitId ? p.measurementUnitId.toString() : null,
                landSize: p.landSize,
                landMouUnitId: p.landMouUnitId ? p.landMouUnitId.toString() : null,
                facing: p.facing,
                roadSize: p.roadSize,
                bedRoom: p.bedRoom ? p.bedRoom.toString() : null,
                bathRoom: p.bathRoom ? p.bathRoom.toString() : null,
                servantRoom: p.servantRoom,
                servantBath: p.servantBath,
                balcony: p.balcony ? p.balcony.toString() : null,
                parking: p.parking ? p.parking.toString() : null,
                titasGas: p.titasGas,
                electricityBackup: p.electricityBackup,
                noOfElevator: p.noOfElevator ? p.noOfElevator.toString() : null,
                buildingStoried: p.buildingStoried,
                unitPerFloor: p.unitPerFloor ? p.unitPerFloor.toString() : null,
                availableFloor: p.availableFloor,
                availableUnit: p.availableUnit,
                ownershipType: (p.ownershipType ?? p.OwnershipType) ? (p.ownershipType ?? p.OwnershipType).toString() : null,
                developerId: p.developerId ? p.developerId.toString() : null,
                handoverYear: p.handoverYear ? new Date(p.handoverYear.toString()) : null,
                constructionStatus: p.constructionStatus ? p.constructionStatus.toString() : null,
                isOccupied: p.isOccupied,
                registrationStatus: p.registrationStatus ? p.registrationStatus.toString() : null,
                timeOfRent: p.timeOfRent ? new Date(p.timeOfRent) : null,
                remarks: p.remarks,
                productPerson: p.productPersonId ? p.productPersonId.toString() : null
            });
            // phones as loaded: a confirmation is only asked when they are changed; also show who else already uses them
            this.originalPhones = { referrer: this.digits(this.referrerPhoneControl.value), seller: this.digits(this.sellerPhoneControl.value) };
            this.checkPhones(true);
        }, 150);
    }

    onSubmit() {
        this.formSubmitted = true;

        if (this.sameProductMatch) {
            this.messageService.add({ severity: 'error', summary: 'Already listed', detail: 'A listing with the same phone, purpose, property type, area, road and house number already exists. Open it from "View listings".' });
            this.showMatchesDialog = true;
            return;
        }
        if (this.needsDuplicateConfirmation && !this.duplicateConfirmed) {
            this.messageService.add({ severity: 'error', summary: 'Confirm the phone number', detail: 'This phone number is on other listings. Tick the confirmation and write why this is a different product (at least 5 characters).' });
            return;
        }

        this.isLoading = true;

        if (this.dcForm.invalid) {
            const invalidFields = Object.keys(this.dcForm.controls).filter((k) => this.dcForm.get(k)?.invalid);
            this.messageService.add({ severity: 'error', summary: 'Form incomplete', detail: `Please check: ${invalidFields.join(', ')}` });
            timer(500).subscribe(() => {
                this.isLoading = false;
                return;
            });

            return;
        }

        const formValue: ProductFormValue = this.dcForm.getRawValue();
        if (this.needsDuplicateConfirmation) {
            formValue.duplicatePhoneConfirmed = true;
            formValue.duplicatePhoneNote = this.dupNote.trim();
        }
        if (this.submissionId && !this.propertyId) {
            formValue.submissionId = this.submissionId;
            formValue.publicDescription = this.publicDescription;
        }
        const requestArgs = this.propertyId ? this.productService.update(this.propertyId, formValue) : this.productService.addBasicInfo(formValue);

        requestArgs.subscribe({
            next: (response: any) => {
                console.log('response :', response);
                if (response.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: this.propertyId ? 'Updated' : 'Added',
                        detail: this.propertyId ? 'Product updated successfully!' : 'Product added successfully!'
                    });

                    if (!this.propertyId) {
                        if (this.submissionId) {
                            // Converted: go back to the inbox, where the submission now shows as Converted.
                            this.router.navigate(['/product/submissions']);
                            this.formSubmitted = false;
                            this.isLoading = false;
                            return;
                        }
                        this.dcForm.reset({
                            cityId: { value: '1', disabled: true }
                        });
                    } else {
                        const target = this.returnUrl ?? '/product/data-collector';
                        this.router.navigate([target], {
                            // Pass page & status via router state so the listing page can
                            // restore pagination without affecting the URL or triggering
                            // an unnecessary data reload via query-param changes.
                            state: this.returnUrl
                                ? { returnPage: this.returnPage, returnStatus: this.returnStatus, returnPurpose: this.returnPurpose, returnDc: this.returnDc, returnSearch: this.returnSearch }
                                : undefined
                        });
                    }
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: response.message || 'Action failed.'
                    });
                }

                this.formSubmitted = false;
                this.isLoading = false;
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong.'
                });
                this.formSubmitted = false;
                this.isLoading = false;
            }
        });
    }

    isInvalid(controlName: string) {
        const control = this.dcForm.get(controlName);
        return control?.invalid && (control.touched || this.formSubmitted);
    }

    private buildOptions(): void {
        const measurementUnits = this.masterDataStore.items().measurementUnits;

        // Populate areas for the currently selected city
        const currentCityId = this.cityIdControl?.value || '1';
        this.areas = this.masterDataStore
            .items()
            .areas.filter((a) => a.cityId.toString() === currentCityId)
            .map((area) => ({ label: area.name, value: area.id.toString() }));

        // Populate zones for the currently selected area (e.g. after store reload)
        const currentAreaId = this.areaIdControl?.value;
        if (currentAreaId) {
            this.zones = this.masterDataStore
                .items()
                .zones.filter((zone) => zone.areaId.toString() === currentAreaId)
                .map((z) => ({ label: z.name, value: z.id.toString() }));
        }

        this.cities = this.masterDataStore.items().cities.map((city) => ({ label: city.name, value: city.id.toString() }));

        this.measurementUnits = measurementUnits.map((u) => ({ label: u.name, value: u.id.toString() }));

        this.developerCompanies = this.masterDataStore.items().developerCompanies.map((d) => ({ label: d.name, value: d.id.toString() }));

        // Set landMouUnitId default only if not already set (preserves edit-mode value)
        const defaultLandUnit = measurementUnits.find((m) => m.isDefault && m.forLand);
        if (defaultLandUnit && !this.landMouUnitIdControl?.value) {
            this.dcForm.patchValue({ landMouUnitId: defaultLandUnit.id.toString() }, { emitEvent: false });
        }

        // Set measurementUnitId default only when adding a new property
        if (!this.propertyId) {
            const defaultUnit = measurementUnits.find((m) => m.isDefault && !m.forLand);
            if (defaultUnit) {
                this.dcForm.patchValue({ measurementUnitId: defaultUnit.id.toString() }, { emitEvent: false });
            }
        }

        // Build property types based on CURRENT purpose, not always Sell
        this.buildPropertyType(this.purposeControl?.value || this.purposeEnum.Sell);
    }

    /** Private method to create form and assign control references */
    private initForm(): void {
        this.dcForm = this.fb.group({
            referrer: [null, [optionValidator(ReferrerTypeOptions)]],
            referrerName: [null, this.baseValidators],
            referrerPhone: [null],
            sellerName: [null, [Validators.required, ...this.baseValidators]],
            sellerPhone: [null, [Validators.required]],
            purpose: [((this.menuStore.allowedPurposes()[0] as PurposeEnum | undefined) ?? PurposeEnum.Sell), [Validators.required, optionValidator(this.purposes)]],
            productType: ['1'],
            propertyTypeId: [null, [Validators.required]],
            cityId: [{ value: '1', disabled: true }, [Validators.required]],
            areaId: [null, [Validators.required]],
            zoneId: [null, [Validators.required]],
            road: [null, [Validators.required]],
            houseNo: [null, [Validators.required]],
            askingPrice: [null],
            serviceCharge: [null],
            size: [null, [Validators.required]],
            measurementUnitId: [{ value: null, disabled: true }, [Validators.required]],
            landSize: [null, [Validators.required]],
            landMouUnitId: [null, [Validators.required]],
            facing: [null, [Validators.required]],
            roadSize: [null, [Validators.required]],
            bedRoom: ['3', [Validators.required]],
            bathRoom: ['3', [Validators.required]],
            servantRoom: [false, [Validators.required]],
            servantBath: [false, [Validators.required]],
            balcony: ['3', [Validators.required]],
            parking: ['1', [Validators.required]],
            titasGas: [false, [Validators.required]],
            electricityBackup: [false],
            noOfElevator: [null],
            buildingStoried: ['G+ ', [Validators.required]],
            unitPerFloor: [null, [Validators.required]],
            availableFloor: [null, [Validators.required]],
            availableUnit: [null, [Validators.required]],
            ownershipType: [null, [Validators.required]],
            developerId: [null],
            handoverYear: [null],
            constructionStatus: [null, [Validators.required]],
            isOccupied: [null],
            registrationStatus: [null],
            timeOfRent: [null],
            remarks: [null],
            productPerson: [null, [Validators.required]]
        });

        this.assignControlReferences();
    }

    /** Private method to dynamically assign AbstractControl references */
    private assignControlReferences(): void {
        Object.keys(this.dcForm.controls).forEach((key) => {
            (this as any)[`${key}Control`] = this.dcForm.get(key) as AbstractControl;
        });
    }

    private setValidators(control: AbstractControl, validators: ValidatorFn[]) {
        control.setValidators(validators);
        control.updateValueAndValidity({ onlySelf: true, emitEvent: false });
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

    /** Returns the category id that contains the currently selected propertyTypeId.
     *  Used to keep the correct tab active in edit mode. */
    get activePropertyCategory(): number {
        const currentTypeId = this.propertyTypeIdControl?.value;
        if (currentTypeId != null) {
            for (const cat of this.propertyCategories) {
                if (this.propertyGroupedTypes[cat.id]?.some((t) => t.value === currentTypeId)) {
                    return cat.id;
                }
            }
        }
        return this.propertyCategories[0]?.id ?? 1;
    }

    showDeveloperDialog() {
        this.displayDeveloperDialog = true;
    }

    onDeveloperSaved() {
        this.masterDataStore.refresh();
    }
}
