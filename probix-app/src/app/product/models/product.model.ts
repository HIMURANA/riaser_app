export enum PurposeEnum {
    Sell = '1',
    Rent = '2',
    Land = '3'
}

export enum FlooringTypeEnum {
    Tiles = '1',
    Marble = '2',
    Wooden = '3',
    Chip = '4',
    Cement = '5',
    Other = '6'
}

export enum PropertyTab {
    MainFeatures = 'Main Features',
    CommonSpaces = 'Common Spaces',
    CommunityFeatures = 'Business & Community Features',
    HealthcareAndRecreational = 'Healthcare & Recreational',
    Nearby = 'Nearby',
    Security = 'Security'
}

export enum PropertyOverviewTab {
    ActivitiesSchedule = 'Activities & Schedule',
    BasicInfo = 'Basic Info',
    FeaturesAminities = 'Features & Aminities',
    PriceCommission = 'Price & Commission',
    ImageVideo = 'Images & Videos'
}

export enum ProductStepEnum {
    All = 0,
    Listing = 2,
    Amenities = 3,
    Price = 4,
    Pictures = 5,
    MOU = 6,
    Request = 7,
    Onboard = 8
}

export interface StepOption {
    value: ProductStepEnum;
    label: string;
    icon: string;
    tooltip: string;
    color: string;
}

export const Steps: StepOption[] = [
    {
        value: ProductStepEnum.All,
        label: 'All',
        icon: 'pi pi-list',
        tooltip: '',
        color: '#cae9ff'
    },
    {
        value: ProductStepEnum.Listing,
        label: 'Listing',
        icon: 'pi pi-check',
        tooltip: 'New List',
        color: '#4895ef'
    },
    {
        value: ProductStepEnum.Amenities,
        label: 'Amenities',
        icon: 'pi pi-sparkles',
        tooltip: 'Feature & Amenities',
        color: '#43aa8b'
    },
    {
        value: ProductStepEnum.Price,
        label: 'Price',
        icon: 'pi pi-wallet',
        tooltip: 'Price & Commission',
        color: '#3f37c9'
    },
    {
        value: ProductStepEnum.Pictures,
        label: 'Pictures',
        icon: 'pi pi-camera',
        tooltip: 'Pictures & Videos',
        color: '#ffccd5'
    },
    {
        value: ProductStepEnum.MOU,
        label: 'MOU',
        icon: 'pi pi-file-plus',
        tooltip: 'Mou & Document Collect',
        color: '#4cc9f0'
    },
    {
        value: ProductStepEnum.Request,
        label: 'Request',
        icon: 'pi pi-book',
        tooltip: 'Request for Onboarding',
        color: '#34a0a4'
    },
    {
        value: ProductStepEnum.Onboard,
        label: 'Onboard',
        icon: 'pi pi-check-circle',
        tooltip: 'Onboarded Product',
        color: '#2dc653'
    }
];

export const OnboardActivitySteps = [
    ...Steps,
    { value: 1, label: 'Data Collect', icon: 'pi pi-list', tooltip: 'Data Collect', color: '#87c38f' },
    { value: 9, label: 'Reject Listing', icon: 'pi pi-times', tooltip: 'Reject Listing', color: '#f94144' },
    { value: 11, label: 'Sold Out', icon: 'pi pi-shield', tooltip: 'Sold Out', color: '#e47023' }
];

export const FlooringOptions = [
    { label: 'Tiles', value: FlooringTypeEnum.Tiles },
    { label: 'Marble', value: FlooringTypeEnum.Marble },
    { label: 'Wooden', value: FlooringTypeEnum.Wooden },
    { label: 'Cement', value: FlooringTypeEnum.Cement },
    { label: 'Other', value: FlooringTypeEnum.Other }
];

export const PurposeOptions = [
    { label: 'Sell', value: PurposeEnum.Sell },
    { label: 'Rent', value: PurposeEnum.Rent },
    { label: 'Land', value: PurposeEnum.Land }
];

export const ReferrerTypeOptions = [
    { value: '1', label: 'Guard' },
    { value: '2', label: 'Caretaker' },
    { value: '3', label: 'Manager' },
    { value: '4', label: 'Broker' },
    { value: '5', label: 'Other' },
    { value: '6', label: 'Company' }
];

export const ConstructionStatusOptions = [
    { label: 'Under Construction', value: '1' },
    { label: 'Used', value: '2' },
    { label: 'Brand New', value: '3' }
];

export const RegistrationStatusOptions = [
    { label: 'Registered', value: '1' },
    { label: 'Unregistered', value: '2' }
];

export const FacingOptions: OptionItem[] = [
    { label: 'North', value: 'North' },
    { label: 'South', value: 'South' },
    { label: 'East', value: 'East' },
    { label: 'West', value: 'West' },
    { label: 'North-East', value: 'North-East' },
    { label: 'North-West', value: 'North-West' },
    { label: 'South-East', value: 'South-East' },
    { label: 'South-West', value: 'South-West' },
    { label: 'Lake View', value: 'Lake View' },
    { label: 'Corner View', value: 'Corner View' }
];

export enum FollowUpTypeEnum {
    Call = 1,
    Meeting = 2,
    Visiting = 3,
    PictureVideo = 4,
    Other = 5
}

export const FollowUpTypeOptions: OptionItem[] = [
    { label: 'Call', value: FollowUpTypeEnum.Call.toString() },
    { label: 'Meeting', value: FollowUpTypeEnum.Meeting.toString() },
    { label: 'Visiting', value: FollowUpTypeEnum.Visiting.toString() },
    { label: 'Picture & Video', value: FollowUpTypeEnum.PictureVideo.toString() },
    { label: 'Other', value: FollowUpTypeEnum.Other.toString() }
];

export interface ProductSchedule {
    property_id: number;
    follow_up_type: number;
    follow_up_date: number;
    remarks?: string;
}

export interface FollowUpSchedule {
    propertyId: number;
    product: any | null;
    followUpType: string;
    followUpDate: number;
    isCompleted: boolean;
    completedNote: string | null;
    url: string | null;
    remarks: string | null;
    id: number;
    createdBy: number;
    updatedBy: number | null;
    createdAt: number;
    updatedAt: number | null;
}

export enum FollowUpType {
    Call = 1,
    Meeting = 2,
    Visit = 3,
    PictureAndVideo = 4,
    Token = 5,
    Registration = 6
}

export const NumericOptions = [
    { label: '1', value: '1' },
    { label: '2', value: '2' },
    { label: '3', value: '3' },
    { label: '4', value: '4' },
    { label: '5', value: '5' },
    { label: '6', value: '6' },
    { label: '7', value: '7' },
    { label: '8', value: '8' }
];

export const Options = [
    { label: '1', value: '1' },
    { label: '2', value: '2' },
    { label: '3', value: '3' },
    { label: '4', value: '4' },
    { label: '5', value: '5' },
    { label: '6', value: '6' },
    { label: '7', value: '7' },
    { label: '9', value: '9' },
    { label: '10', value: '10' },
    { label: '11', value: '12' },
    { label: '13', value: '13' },
    { label: '14', value: '14' },
    { label: '15', value: '15' },
    { label: '16', value: '16' }
];

export enum PropertyChannel {
    InHouse = '1',
    Company = '2',
    AgentAndMedia = '3'
}

export const PropertyChannelOptions = [
    { label: 'In House', value: PropertyChannel.InHouse },
    { label: 'Company', value: PropertyChannel.Company },
    { label: 'Agent & Media', value: PropertyChannel.AgentAndMedia }
];

export enum OwnershipType {
    LandOwner = '1',
    FlatOwner = '2',
    Developer = '3',
    OwnerByAgreement = '4'
}

export const OwnershipOptions = [
    { label: 'Land Owner', value: OwnershipType.LandOwner },
    { label: 'Flat Owner', value: OwnershipType.FlatOwner },
    { label: 'Developer', value: OwnershipType.Developer }
];

export const LandOwnershipOptions = [
    { label: 'Land Owner', value: OwnershipType.LandOwner },
    { label: 'Agreement (বায়নাকারী)', value: OwnershipType.OwnerByAgreement }
];

export type OptionItem = {
    label: string;
    value: string;
};

export interface OnboardApprovalRequest {
    productId: number;
    propertyId: string;
    isPublished?: boolean | null;
    title?: string | null;
}

export interface OnboardActivity {
    productIds: number[];
    status: number;
    visitedAt?: number;
    isPublished?: boolean;
    remarks?: string;
}

export enum ProductOnboardStatus {
    All = 0,
    DataCollect = 1,
    ApproveForListing = 2,
    AddFeatureAndAmenities = 3,
    AddPricingAndCommission = 4,
    VisualDone = 5,
    MouDone = 6,
    OnboardRequest = 7,
    ApproveOnboard = 8,
    RejectListing = 9,
    RejectOnboard = 10,
    SoldOut = 11
}

export enum FileType {
    Image = 1,
    Video = 2,
    FloorPlan = 3,
    Thumbnail = 4,
    MouFile = 5,
    LeadFollowUp = 6
}

export interface ProductFormValue {
    referrer: string | null;
    referrerName: string | null;
    referrerPhone: string | null;

    sellerName: string | null;
    sellerPhone: string | null;

    purpose: string;
    productType: string | null;
    propertyTypeId: number | null;
    cityId: string | null;
    areaId: string | null;
    zoneId: string | null;

    road: string | null;
    houseNo: string | null;
    askingPrice: string | null;
    serviceCharge: string | null;

    size: string | null;
    measurementUnitId: string | null;
    landSize: string | null;
    landMouUnitId: string;
    facing: string | null;
    roadSize: string | null;

    bedRoom: string | null;
    bathRoom: string | null;
    servantRoom: boolean | null;
    servantBath: boolean | null;
    balcony: string | null;
    parking: string | null;
    titasGas: boolean | null;
    noOfElevator: string | null;
    electricityBackup: boolean | null;

    buildingStoried: string | null;
    unitPerFloor: string | null;
    availableFloor: string | null;
    availableUnit: string | null;
    ownershipType: string | null;

    developerId: string | null;
    handoverYear: string | null;
    constructionStatus: number | null;
    isOccupied: boolean | null;
    registrationStatus: number | null;
    timeOfRent: number | null;

    remarks: string | null;

    productPerson: string | null;
    /** Set when the DC form was opened from a public submission: the backend then links and converts it. */
    submissionId?: number | null;
    publicDescription?: string | null;
    /** The data collector checked the listings that share the phone and confirms this is a different product. */
    duplicatePhoneConfirmed?: boolean | null;
    duplicatePhoneNote?: string | null;
}

/** An existing listing that uses a phone number typed in the DC form (GET api/product/phone-check). */
export interface PhoneMatch {
    id: number;
    propertyCode: string | null;
    title: string | null;
    purpose: number;
    propertyTypeId: number;
    propertyType: string | null;
    areaId: number;
    area: string | null;
    road: string | null;
    houseNo: string | null;
    askingPrice: string | null;
    availableFloor: string | null;
    availableUnit: string | null;
    sellerName: string | null;
    sellerPhone: string | null;
    referrerName: string | null;
    referrerPhone: string | null;
    /** "seller" and/or "referrer": which phone field of that listing matched. */
    matchedOn: string[];
    dcId: number;
    dcName: string | null;
    productPersonId: number | null;
    productPersonName: string | null;
    branch: string | null;
    /** Latest onboarding stage name, e.g. "ApproveForListing". */
    status: string;
    createdAt: number;
    /** Same purpose, property type, area, road and house number as the product being entered. */
    sameProduct: boolean;
}

export interface ProductBasicInfo {
    id: number;

    referrer?: number | null;
    referrerName?: string | null;
    referrerPhone?: string | null;

    sellerName?: string | null;
    sellerPhone?: string | null;

    purpose: number;
    productType: number;

    propertyTypeId: number;
    propertyTypeName: string;

    cityId: number;
    cityName: string;

    areaId: number;
    areaName: string;

    zoneId: number;
    zoneName: string;

    road: string;
    houseNo: string;

    size?: string | null;

    askingPrice?: string | null;
    serviceCharge?: string | null;

    measurementUnitId?: number | null;
    measurementUnitName?: string | null;

    landSize: string;
    landMouUnitId: number;

    facing?: string | null;
    roadSize?: string | null;

    bedRoom?: string | null;
    bathRoom?: string | null;
    servantRoom?: boolean | null;
    servantBath?: boolean | null;
    balcony?: string | null;
    parking?: string | null;
    noOfElevator?: string | null;
    titasGas?: boolean | null;
    electricityBackup?: boolean | null;

    buildingStoried?: string | null;
    availableFloor?: string | null;
    availableUnit?: string | null;
    unitPerFloor?: string | null;
    OwnershipType?: string | null;

    developerId?: number | null;
    developerName?: string | null;
    handoverYear?: string | null;

    constructionStatus?: number | null;
    isOccupied?: boolean | null;

    registrationStatus?: number | null;
    remarks?: string | null;

    dcId: number;
    dcName: string;

    createdAt: number;
    lastStatus: OnboardActivity;
    activities?: OnboardActivity[] | null;
}

export interface ProductFeature {
    property_id: number;

    terrace: boolean;
    planter: boolean;
    lobby_in_building: boolean;
    double_giazed_windows: boolean;
    central_air_con: boolean;
    electricity_backup: boolean;

    flooring: number;

    elevator_in_building: boolean;
    no_of_elevator: number;
    service_elevator: boolean;
    furnished: boolean;
    twenty_four_hour_help_desk: boolean;
    prayer_room: boolean;
    other_rooms: string;

    waiting_area: boolean;
    storage_area: boolean;
    community_space: boolean;
    business_center: boolean;
    conference_room: boolean;
    intercom: boolean;
    atm_facilities: boolean;
    other_facilities: string;

    barbeque_area: boolean;
    day_care_center: boolean;
    first_aid_medical_center: boolean;
    gym: boolean;
    lawn_or_garden: boolean;
    swimming_pool: boolean;
    steam_room: boolean;
    jacuzzi: boolean;
    sports_area: boolean;

    nearby_schools: string;
    nearby_hospitals: string;
    nearby_shopping_mall: string;
    airport_distance: number;
    nearby_public_transport: string;
    other_nearby_places: string;

    pet_policy: boolean;
    maintenance_staff: boolean;
    canteen: boolean;
    laundry: boolean;
    cleaning_services: boolean;
    interior: boolean;
    cctv_security: boolean;
    fire_exit: boolean;
    fire_extenguisher: boolean;
    fire_hose: boolean;
    sprinkler: boolean;
    guard: boolean;
    visitor_log: boolean;
    fire_alarm: boolean;
}

export interface ProductPrice {
    property_id: number;

    offer_price: number;
    bottom_price: number;
    commission_percent?: number | null;
    commission_fixed: number;
    commission_amount: number;

    property_channel: number;

    company_name?: string;
    contact_person?: string;
    contact_phone_no?: string;

    agreement_upload?: string;
}

export interface ProductDetailsResponse {
    propertyId: number;
    price: ProductPriceResponse;
    features: ProductFeaturesResponse;
    mediaFiles: ProductMediaResponse[];
}

export interface ProductPriceResponse {
    id: number;
    propertyId: number;
    offerPrice: number;
    bottomPrice: number;
    commissionPercent: number | null;
    commissionFixed: number;
    commissionAmount: number;
    propertyChannel: number;
    companyName: string | null;
    contactPerson: string | null;
    contactPhoneNo: string | null;
    agreementUpload: string | null;
}

export interface ProductFeaturesResponse {
    id: number;
    propertyId: number;
    terrace: boolean;
    planter: boolean;
    lobbyInBuilding: boolean;
    doubleGiazedWindows: boolean;
    centralAirCon: boolean;
    electricityBackup: boolean;
    flooring: number;
    elevatorInBuilding: boolean;
    noOfElevator: number;
    serviceElevator: boolean;
    furnished: boolean;
    twentyFourHoursHelpDesk: boolean;
    prayerRoom: boolean;
    otherRooms: string;
    waitingArea: boolean;
    storageArea: boolean;
    communitySpace: boolean;
    businessCenter: boolean;
    conferenceRoom: boolean;
    intercom: boolean;
    atmFacilities: boolean;
    otherFacilities: string;
    barbequeArea: boolean;
    dayCareCenter: boolean;
    firstAidMedicalCenter: boolean;
    gym: boolean;
    lawnOrGarden: boolean;
    swimmingPool: boolean;
    steamRoom: boolean;
    jacuzzi: boolean;
    sportsArea: boolean;
    nearbySchools: string;
    nearbyHospitals: string;
    nearbyShoppingMall: string;
    airportDistance: number;
    nearbyPublicTransport: string;
    otherNearbyPlaces: string;
    petPolicy: boolean;
    maintenanceStaff: boolean;
    canteen: boolean;
    laundry: boolean;
    cleaningServices: boolean;
    interior: boolean;
    cctvSecurity: boolean;
    fireExit: boolean;
    fireExtenguisher: boolean;
    fireHose: boolean;
    sprinkler: boolean;
    guard: boolean;
    visitorLog: boolean;
    fireAlarm: boolean;
}

export interface ProductMediaResponse {
    id: number;
    propertyId: number;
    mediaType: number;
    url: string;
    sort: number | null;
}
