import { Injectable, inject } from '@angular/core';
import { MenuStore } from '@/store/user/menu.store';
import { HttpClient } from '@angular/common/http';

import { from, Observable, of } from 'rxjs';

import { OnboardActivity, OnboardApprovalRequest, PhoneMatch, ProductBasicInfo, ProductFeature, ProductFormValue, ProductPrice, ProductSchedule } from '../models/product.model';
import { ApiResponse } from '@/store/master/master.interface';
import { environment } from '@/environments/environment';
import { FormGroup } from '@angular/forms';

const API_BASE = environment.apiBaseUrl;

@Injectable({
    providedIn: 'root'
})
export class ProductService {
    apiUrl = (path: string) => `${API_BASE}/product/${path}`;

    private readonly menuStore = inject(MenuStore);

    constructor(private http: HttpClient) {}

    // ✅ Mapping function
    private mapToDto(form: ProductFormValue) {
        return {
            referrer: form.referrer ? Number(form.referrer) : null,
            referrer_name: form.referrerName,
            referrer_phone: form.referrerPhone,
            seller_name: form.sellerName,
            seller_phone: form.sellerPhone,
            purpose: Number(form.purpose),
            product_type: Number(form.productType),
            property_type_id: Number(form.propertyTypeId),
            city_id: Number(form.cityId),
            area_id: Number(form.areaId),
            zone_id: Number(form.zoneId),
            road: form.road,
            house_no: form.houseNo,
            asking_price: form.askingPrice?.toString(),
            service_charge: form.serviceCharge?.toString(),
            size: form.size?.toString(),
            measurement_unit_id: form.measurementUnitId ? Number(form.measurementUnitId) : null,
            land_size: form.landSize?.toString(),
            land_mou_unit_id: Number(form.landMouUnitId),
            facing: form.facing,
            road_size: form.roadSize?.toString(),
            bed_room: form.bedRoom,
            bath_room: form.bathRoom,
            servant_room: form.servantRoom,
            servant_bath: form.servantBath,
            balcony: form.balcony,
            parking: form.parking,
            titas_gas: form.titasGas,
            no_of_elevator: form.noOfElevator,
            electricity_backup: form.electricityBackup,
            building_storied: form.buildingStoried,
            unit_per_floor: form.unitPerFloor,
            available_floor: form.availableFloor,
            available_unit: form.availableUnit,
            ownership_type: form.ownershipType ? Number(form.ownershipType) : null,
            developer_id: form.developerId ? Number(form.developerId) : null,
            handover_year: form.handoverYear,
            construction_status: form.constructionStatus ? Number(form.constructionStatus) : null,
            is_occupied: form.isOccupied !== null && form.isOccupied !== undefined ? Boolean(form.isOccupied) : null,
            registration_status: form.registrationStatus ? Number(form.registrationStatus) : null,
            time_of_rent: form.timeOfRent ? Number(form.timeOfRent) : null,
            remarks: form.remarks,
            product_person_id: Number(form.productPerson),
            public_description: form.publicDescription ?? undefined,
            submission_id: form.submissionId ?? undefined,
            duplicate_phone_confirmed: form.duplicatePhoneConfirmed ?? undefined,
            duplicate_phone_note: form.duplicatePhoneNote ?? undefined
        };
    }

    private mapFeatureToDto(form: FormGroup): ProductFeature {
        const value = form.value;

        return {
            property_id: Number(value?.propertyId) ?? 0, // make sure to pass property id
            terrace: value.terrace,
            planter: value.planter,
            lobby_in_building: value.lobbyInBuilding,
            double_giazed_windows: value.doubleGiazedWindows,
            central_air_con: value.centralAirCon,
            electricity_backup: value.electricityBackup,
            flooring: Number(value.flooring),
            elevator_in_building: value.elevatorInBuilding,
            no_of_elevator: value.noOfElevator ? Number(value.noOfElevator) : 0,
            service_elevator: value.serviceElevator,
            furnished: value.furnished,
            twenty_four_hour_help_desk: value.twentyFourHoursHelpDesk,

            prayer_room: value.prayerRoom,
            waiting_area: value.waitingArea,
            conference_room: value.conferenceRoom,
            community_space: value.communitySpace,
            storage_area: value.storageArea,
            other_rooms: value.otherRooms ?? '',

            business_center: value.businessCenter,
            intercom: value.intercom,
            pet_policy: value.petPolicy,
            canteen: value.canteen,
            laundry: value.laundry,
            maintenance_staff: value.maintenanceStaff,
            cleaning_services: value.cleaningServices,
            atm_facilities: value.atmFacilities,
            other_facilities: value.otherFacilities ?? '',

            first_aid_medical_center: value.firstAidMedicalCenter,
            gym: value.gym,
            day_care_center: value.dayCareCenter,
            barbeque_area: value.barbequeArea,
            lawn_or_garden: value.lawnOrGarden,
            swimming_pool: value.swimmingPool,
            sports_area: value.sportsArea,
            steam_room: value.steamRoom,
            jacuzzi: value.jacuzzi,

            nearby_schools: value.nearbySchools ?? '',
            nearby_hospitals: value.nearbyHospitals ?? '',
            nearby_shopping_mall: value.nearbyShoppingMall ?? '',
            airport_distance: value.airportDistance ? Number(value.airportDistance) : 0,
            nearby_public_transport: value.nearbyPublicTransport ?? '',
            other_nearby_places: value.otherNearbyPlaces ?? '',

            cctv_security: value.cctvSecurity,
            fire_exit: value.fireExit,
            fire_extenguisher: value.fireExtenguisher,
            fire_hose: value.fireHose,
            sprinkler: value.sprinkler,
            guard: value.guard,
            visitor_log: value.visitorLog,
            fire_alarm: value.fireAlarm,

            // optional fields
            interior: value.interior
        };
    }

    private mapPriceToDto(form: FormGroup): ProductPrice {
        console.log('form :', form);
        const value = form.value;
        console.log('value :', value);

        return {
            property_id: Number(value.propertyId) ?? 0,

            offer_price: Number(value.offerPrice) ?? 0,
            bottom_price: Number(value.bottomPrice) ?? 0,

            commission_percent: value.commissionPercent !== null && value.commissionPercent !== undefined ? Number(value.commissionPercent) : null,

            commission_fixed: Number(value.commissionFixed) ?? 0,
            commission_amount: Number(value.commissionFixed) ?? 0,

            property_channel: Number(value.propertyChannel),

            company_name: value.companyName?.trim() || undefined,
            contact_person: value.contactPerson?.trim() || undefined,
            contact_phone_no: value.contactPhoneNo?.trim() || undefined,

            agreement_upload: value.agreementUpload || undefined
        };
    }

    getBasicInfo(id: number): Observable<ApiResponse<{ property: ProductBasicInfo }>> {
        return this.http.get<ApiResponse<{ property: ProductBasicInfo }>>(this.apiUrl(`basic-info?id=${id}`)); // Assumed from property overview details
    }

    // Flattened basic info (city/area/zone/property-type names resolved) for a single product.
    getBasicInfoFull(id: number): Observable<ApiResponse<any>> {
        return this.http.get<ApiResponse<any>>(this.apiUrl(`basic-info-full?id=${id}`));
    }

    /** Listings that already use these phone numbers, each flagged when it is the same product as the one typed. */
    checkPhone(q: { referrerPhone?: string | null; sellerPhone?: string | null; excludeId?: number | null; purpose?: string | null; propertyTypeId?: string | number | null; areaId?: string | number | null; road?: string | null; houseNo?: string | null }): Observable<ApiResponse<PhoneMatch[]>> {
        const params: Record<string, string> = {};
        (Object.keys(q) as (keyof typeof q)[]).forEach((k) => {
            const v = q[k];
            if (v !== null && v !== undefined && String(v).trim() !== '') params[k] = String(v);
        });
        return this.http.get<ApiResponse<PhoneMatch[]>>(this.apiUrl('phone-check'), { params });
    }

    addBasicInfo(form: ProductFormValue): Observable<any> {
        const dto = this.mapToDto(form);
        return this.http.put(this.apiUrl('basic'), dto);
    }

    addFeature(form: FormGroup): Observable<any> {
        const dto = this.mapFeatureToDto(form);
        return this.http.put(this.apiUrl('feature'), dto);
    }

    addPrice(form: FormGroup): Observable<any> {
        const dto = this.mapPriceToDto(form);
        return this.http.put(this.apiUrl('price'), dto);
    }

    addSchedule(payload: ProductSchedule): Observable<any> {
        return this.http.put(this.apiUrl('follow-up'), payload);
    }

    getFollowUpHistory(propertyId: number): Observable<ApiResponse<any[]>> {
        return this.http.get<ApiResponse<any[]>>(this.apiUrl(`follow-up?propertyId=${propertyId}`));
    }

    completeSchedule(payload: FormData): Observable<any> {
        return this.http.put(this.apiUrl('follow-up/complete'), payload);
    }

    // ✅ API: Update Product
    update(id: number, form: ProductFormValue): Observable<any> {
        const dto = this.mapToDto(form);
        return this.http.put(this.apiUrl(`basic/${id}`), dto);
    }

    // ✅ API: Delete Product
    delete(id: number): Observable<any> {
        return this.http.delete(this.apiUrl(`${id}`));
    }

    approveOnboard(payload: OnboardApprovalRequest): Observable<any> {
        return this.http.put(this.apiUrl('onboard-approve'), payload);
    }

    addOnboardActivity(payload: OnboardActivity): Observable<any> {
        // Step forward is permission-driven (Role Permission > Access Rules > "Product step: ..."); the API enforces it too.
        if (!this.menuStore.canSetProductStep(Number(payload.status))) {
            return of({ success: false, message: 'Your role may not move a property to this step.' });
        }
        return this.http.put(this.apiUrl('onboard-activity'), payload);
    }
}
