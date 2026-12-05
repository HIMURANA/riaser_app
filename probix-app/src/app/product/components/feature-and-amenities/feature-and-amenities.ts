import { Component, EventEmitter, Input, OnDestroy, OnInit, Output, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import { DialogModule } from 'primeng/dialog';
import { CheckboxModule } from 'primeng/checkbox';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { CommonModule } from '@angular/common';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { TabsModule } from 'primeng/tabs';
import { MessageModule } from 'primeng/message';

import { FlooringOptions, FlooringTypeEnum, ProductOnboardStatus, PropertyTab } from '@/product/models/product.model';
import { ProductService } from '@/product/services/product.service';
import { ApiResponse } from '@/store/master/master.interface';
import { MessageService } from 'primeng/api';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { SubmissionService } from '@/product/services/submission.service';

@Component({
    selector: 'app-feature-and-amenities',
    imports: [ReactiveFormsModule, CommonModule, DialogModule, CheckboxModule, InputTextModule, ButtonModule, SelectModule, TextareaModule, TabsModule, MessageModule],
    templateUrl: './feature-and-amenities.html',
    styleUrl: './feature-and-amenities.scss'
})
export class FeatureAndAmenities implements OnInit {
    visible = true;
    loading = false;

    flooringOptions = FlooringOptions;
    propertyTab = PropertyTab;

    form: FormGroup;
    private submissions = inject(SubmissionService);

    /** Public-submission amenity keys -> this form's controls (kept in sync with the backend AmenityCatalog). */
    private static readonly SUBMISSION_AMENITY_CONTROLS: Record<string, string> = {
        lift: 'elevatorInBuilding', service_lift: 'serviceElevator', lobby: 'lobbyInBuilding', terrace: 'terrace', planter: 'planter', central_ac: 'centralAirCon',
        double_glazed: 'doubleGiazedWindows', furnished: 'furnished', intercom: 'intercom', storage: 'storageArea', community_space: 'communitySpace', prayer_room: 'prayerRoom',
        helpdesk: 'twentyFourHoursHelpDesk', cctv: 'cctvSecurity', guard: 'guard', visitor_log: 'visitorLog', fire_alarm: 'fireAlarm', fire_exit: 'fireExit',
        fire_extinguisher: 'fireExtenguisher', sprinkler: 'sprinkler', fire_hose: 'fireHose', generator: 'electricityBackup', maintenance: 'maintenanceStaff',
        cleaning: 'cleaningServices', laundry: 'laundry', canteen: 'canteen', gym: 'gym', swimming_pool: 'swimmingPool', garden: 'lawnOrGarden', sports: 'sportsArea',
        steam_room: 'steamRoom', jacuzzi: 'jacuzzi', bbq: 'barbequeArea', daycare: 'dayCareCenter', first_aid: 'firstAidMedicalCenter', atm: 'atmFacilities', pet_friendly: 'petPolicy'
    };

    tabs = Object.values(PropertyTab);
    activeTab: PropertyTab = PropertyTab.MainFeatures;
    private previousTab = this.activeTab;

    flooringControl!: AbstractControl;
    noOfElevatorControl!: AbstractControl;

    // Form control references will be created dynamically
    swimmingPoolControl!: AbstractControl;
    interiorControl!: AbstractControl;
    furnishedControl!: AbstractControl;
    terraceControl!: AbstractControl;
    planterControl!: AbstractControl;
    lobbyInBuildingControl!: AbstractControl;
    doubleGiazedWindowsControl!: AbstractControl;
    centralAirConControl!: AbstractControl;
    electricityBackupControl!: AbstractControl;
    elevatorInBuildingControl!: AbstractControl;
    serviceElevatorControl!: AbstractControl;
    twentyFourHoursHelpDeskControl!: AbstractControl;
    prayerRoomControl!: AbstractControl;
    waitingAreaControl!: AbstractControl;
    conferenceRoomControl!: AbstractControl;
    communitySpaceControl!: AbstractControl;
    storageAreaControl!: AbstractControl;
    otherRoomsControl!: AbstractControl;
    businessCenterControl!: AbstractControl;
    intercomControl!: AbstractControl;
    petPolicyControl!: AbstractControl;
    canteenControl!: AbstractControl;
    laundryControl!: AbstractControl;
    maintenanceStaffControl!: AbstractControl;
    cleaningServicesControl!: AbstractControl;
    atmFacilitiesControl!: AbstractControl;
    otherFacilitiesControl!: AbstractControl;
    firstAidMedicalCenterControl!: AbstractControl;
    gymControl!: AbstractControl;
    dayCareCenterControl!: AbstractControl;
    barbequeAreaControl!: AbstractControl;
    lawnOrGardenControl!: AbstractControl;
    sportsAreaControl!: AbstractControl;
    steamRoomControl!: AbstractControl;
    jacuzziControl!: AbstractControl;
    nearbySchoolsControl!: AbstractControl;
    nearbyHospitalsControl!: AbstractControl;
    nearbyShoppingMallControl!: AbstractControl;
    airportDistanceControl!: AbstractControl;
    nearbyPublicTransportControl!: AbstractControl;
    otherNearbyPlacesControl!: AbstractControl;
    cctvSecurityControl!: AbstractControl;
    fireExitControl!: AbstractControl;
    fireExtenguisherControl!: AbstractControl;
    fireHoseControl!: AbstractControl;
    sprinklerControl!: AbstractControl;
    guardControl!: AbstractControl;
    visitorLogControl!: AbstractControl;
    fireAlarmControl!: AbstractControl;

    constructor(
        private fb: FormBuilder,
        private productService: ProductService,
        private messageService: MessageService,
        public ref: DynamicDialogRef,
        public config: DynamicDialogConfig
    ) {
        this.form = this.fb.group({
            // 🏠 Main Features
            propertyId: [this.config.data.propertyId],
            swimmingPool: [false],
            interior: [false],
            furnished: [false],
            terrace: [false],
            planter: [false],
            lobbyInBuilding: [false],
            doubleGiazedWindows: [false],
            centralAirCon: [false],
            electricityBackup: [true],
            flooring: [FlooringTypeEnum.Tiles, [Validators.required]],
            elevatorInBuilding: [true],
            noOfElevator: [null, [Validators.required]],
            serviceElevator: [false],
            twentyFourHoursHelpDesk: [true],

            // 🛏️ Rooms
            prayerRoom: [false],
            waitingArea: [false],
            conferenceRoom: [false],
            communitySpace: [false],
            storageArea: [false],
            otherRooms: [''],

            // 🌳 Business & Community Features
            businessCenter: [false],
            intercom: [true],
            petPolicy: [false],
            canteen: [false],
            laundry: [false],
            maintenanceStaff: [false],
            cleaningServices: [false],
            atmFacilities: [false],
            otherFacilities: [''],

            // 🏥 Healthcare & Recreational
            firstAidMedicalCenter: [false],
            gym: [false],
            dayCareCenter: [false],
            barbequeArea: [false],
            lawnOrGarden: [false],
            sportsArea: [false],
            steamRoom: [false],
            jacuzzi: [false],

            // 📍 Nearby
            nearbySchools: [null, [Validators.required]],
            nearbyHospitals: [null, [Validators.required]],
            nearbyShoppingMall: [null, [Validators.required]],
            airportDistance: [null, [Validators.required]],
            nearbyPublicTransport: [null, [Validators.required]],
            otherNearbyPlaces: [null],

            // 🔒 Safety
            cctvSecurity: [true],
            fireExit: [true],
            fireExtenguisher: [true],
            fireHose: [false],
            sprinkler: [false],
            guard: [true],
            visitorLog: [false],
            fireAlarm: [false]
        });

        this.assignControlReferences();
    }

    ngOnInit(): void {
        // If this property came from a public submission, pre-tick the amenities the owner selected (staff still review and save).
        const propertyId = Number(this.config.data?.propertyId);
        if (propertyId) {
            this.submissions.byProduct(propertyId).subscribe({
                next: (res) => {
                    const keys = res.data?.amenities ?? [];
                    for (const key of keys) {
                        const control = this.form.get(FeatureAndAmenities.SUBMISSION_AMENITY_CONTROLS[key]);
                        if (control) control.setValue(true);
                    }
                },
                error: () => {} // optional convenience: never blocks the amenities step
            });
        }

        // Add dynamic validator: if elevatorInBuilding is true => noOfElevator required
        this.elevatorInBuildingControl.valueChanges.subscribe((value) => {
            if (value) {
                this.noOfElevatorControl.setValidators([Validators.required, Validators.min(1)]);
            } else {
                this.noOfElevatorControl.clearValidators();
                this.noOfElevatorControl.setValue(null);
            }
            this.noOfElevatorControl.updateValueAndValidity();
        });
    }

    onTabChange(newTab: any) {
        if (!this.canLeaveTab(this.previousTab)) {
            // prevent change — revert to previous tab
            setTimeout(() => {
                this.activeTab = this.previousTab;
            }, 0);
            return;
        }

        // allowed to navigate — update previousTab
        this.previousTab = newTab;
        this.activeTab = newTab;
    }

    onSave() {
        const currentIndex = this.tabs.indexOf(this.activeTab);
        if (!this.canLeaveTab(this.activeTab)) {
            // keep user here
            return;
        }

        // Move to next or submit
        if (currentIndex < this.tabs.length - 1) {
            const next = this.tabs[currentIndex + 1];
            this.previousTab = next;
            this.activeTab = next;
        } else {
            this.submitForm();
        }
    }

    canLeaveTab(tab: string): boolean {
        const rules: Record<string, string[]> = {
            [PropertyTab.MainFeatures]: ['flooring'],
            [PropertyTab.CommonSpaces]: [], // example
            [PropertyTab.CommunityFeatures]: [],
            [PropertyTab.HealthcareAndRecreational]: [],
            [PropertyTab.Nearby]: ['nearbySchools', 'nearbyHospitals', 'nearbyShoppingMall', 'airportDistance', 'nearbyPublicTransport'],
            [PropertyTab.Security]: []
        };

        const requiredControls = rules[tab] ?? [];
        let valid = true;

        // Mark all required controls touched and run validators
        for (const name of requiredControls) {
            const ctrl = this.form.get(name);
            if (ctrl) {
                ctrl.markAsTouched({ onlySelf: true });
                ctrl.updateValueAndValidity({ onlySelf: true });
                if (ctrl.invalid) valid = false;
            }
        }

        // Additionally run cross-field rule(s) for MainFeatures
        if (tab === PropertyTab.MainFeatures) {
            if (this.elevatorInBuildingControl.value) {
                this.noOfElevatorControl.markAsTouched({ onlySelf: true });
                this.noOfElevatorControl.updateValueAndValidity({ onlySelf: true });
                if (this.noOfElevatorControl.invalid) valid = false;
            }
        }

        if (!valid) {
            this.focusFirstInvalidControl();
            return false;
        }
        return true;
    }

    private focusFirstInvalidControl() {
        setTimeout(() => {
            const el = document.querySelector('.ng-invalid[formcontrolname]') as HTMLElement | null;
            if (el) {
                const input = el.tagName === 'INPUT' || el.tagName === 'SELECT' || el.tagName === 'TEXTAREA' ? el : (el.querySelector('input,select,textarea') as HTMLElement | null);
                if (input && typeof input.focus === 'function') {
                    input.focus();
                } else {
                    el.focus?.();
                }
            }
        }, 50);
    }

    submitForm() {
        if (this.form.valid) {
            this.loading = true;
            this.productService.addFeature(this.form).subscribe({
                next: (response: ApiResponse<any>) => {
                    if (response.success) {
                        this.messageService.add({
                            severity: 'success',
                            summary: 'Added',
                            detail: 'Product Feature add successfully!'
                        });

                        this.form.reset();
                        this.ref?.close(ProductOnboardStatus.AddFeatureAndAmenities);
                    } else {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Error',
                            detail: response.data.message || 'Action failed.'
                        });
                    }
                    this.loading = false;
                },
                error: (err) => {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: err.error?.message || 'Something went wrong.'
                    });
                    this.loading = false;
                }
            });
        } else {
            this.form.markAllAsTouched();
            this.focusFirstInvalidControl();
        }
    }

    onCancel() {
        this.visible = false;
        this.ref?.close();
    }

    isInvalid(controlName: string) {
        const control = this.form.get(controlName);
        return control?.invalid && control.touched;
    }

    ngOnDestroy(): void {}

    private assignControlReferences(): void {
        Object.keys(this.form.controls).forEach((key) => {
            (this as any)[`${key}Control`] = this.form.get(key) as AbstractControl;
        });
    }
}
