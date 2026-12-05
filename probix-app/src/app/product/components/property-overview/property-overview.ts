import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';
import {
    FileType,
    FollowUpSchedule,
    FollowUpTypeOptions,
    OnboardActivity,
    OnboardActivitySteps,
    ProductBasicInfo,
    ProductDetailsResponse,
    ProductFeaturesResponse,
    ProductOnboardStatus,
    ProductSchedule,
    PropertyOverviewTab,
    PurposeEnum,
    ReferrerTypeOptions,
    Steps
} from '@/product/models/product.model';
import { ProductService } from '@/product/services/product.service';
import { MediaPriority, MediaPriorityOptions, MediaShootType, MediaShootTypeOptions } from '@/media/models/media.model';
import { Router } from '@angular/router';
import { SelectButtonModule } from 'primeng/selectbutton';
import { MouShortNamePipe } from '@/shared/pipes/mou-short-name.pipe';
import { OptionLabelPipe } from '@/shared/pipes/option-label.pipe';
import { UserNamePipe } from '@/shared/pipes/user-name.pipe';
import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, effect, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { AccordionModule } from 'primeng/accordion';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { DialogService, DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { ImageModule } from 'primeng/image';
import { InputIconModule } from 'primeng/inputicon';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { TimelineModule } from 'primeng/timeline';
import { TooltipModule } from 'primeng/tooltip';

import { jsPDF } from 'jspdf';

import { PriceAndCommission } from '../price-and-commission/price-and-commission';
import { PropertyMedia } from '../property-media/property-media';
import { openMediaRequestForm } from '@/media/components/media-dialogs';
import { ScheduleDialogComponent } from '@/lead-management/components/schedule-dialog/schedule-dialog.component';
import { ActivityThread, ThreadStep } from '@/shared/components/activity-thread/activity-thread';

const API_BASE = environment.apiBaseUrl;
const MEDIA_URL = environment.mediaUrl;

export type ProductFeatureItem = {
    key: keyof ProductFeaturesResponse;
    label: string;
    icon: string;
};

@Component({
    selector: 'app-property-overview',
    imports: [
        MouShortNamePipe,
        OptionLabelPipe,
        UserNamePipe,

        CommonModule,
        FormsModule,
        ReactiveFormsModule,

        TimelineModule,
        CardModule,
        ButtonModule,
        DialogModule,
        IconFieldModule,
        InputIconModule,
        AccordionModule,
        SelectModule,
        MessageModule,
        TextareaModule,
        DatePickerModule,
        ProgressSpinnerModule,
        TagModule,
        TabsModule,
        TooltipModule,
        ImageModule,

        // Dynamic dialog components
        PriceAndCommission,
        PropertyMedia,
        ScheduleDialogComponent,
        ActivityThread
    ],
    templateUrl: './property-overview.html',
    styleUrl: './property-overview.scss',
    providers: [MouShortNamePipe]
})
export class PropertyOverview {
    menuStore = inject(MenuStore);
    usersStore = inject(UsersStore);
    mouShortName = inject(MouShortNamePipe);

    apiUrl = (path: string) => `${API_BASE}/product/${path}`;
    mediaUrl = (path: string) => `${MEDIA_URL}/${path}`;

    defaultNoImg = '/images/media/no-image.png';

    visible = true;
    scheduleDialog = signal(false);
    isFollowUpDone = signal(false);
    isLoading = signal(false);
    isGeneratingPdf = signal(false);

    get users() {
        return this.usersStore.users();
    }
    activitySteps = OnboardActivitySteps;
    followUpTypeOptions = FollowUpTypeOptions;

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    purposeEnum = PurposeEnum;
    productOnboardStatus = ProductOnboardStatus;

    property: ProductBasicInfo;
    activities: any[] = [];

    /** Onboarding steps as chat events (status number -> label / icon / colour). */
    stepMap: Record<number, ThreadStep> = Object.fromEntries(OnboardActivitySteps.map((s) => [s.value, { label: s.label, icon: s.icon, color: s.color }]));

    /** Activities for the chat thread; a listing visit date is added to its note. */
    get threadActivities(): any[] {
        return this.activities.map((a) => ({
            id: a.id,
            status: a.status,
            createdBy: a.createdBy,
            createdAt: a.createdAt,
            assignTo: null,
            remarks: [a.status == ProductOnboardStatus.ApproveForListing && a.visitedAt ? `Visit on ${new Date(a.visitedAt).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })}` : '', a.remarks].filter(Boolean).join(' · ') || null
        }));
    }
    currentDateTime = new Date().getTime();
    selectedSchedule: any;

    propertyOverviewTab = PropertyOverviewTab;
    tabs = Object.values(PropertyOverviewTab);
    activeTab: PropertyOverviewTab = PropertyOverviewTab.ActivitiesSchedule;

    referrerTypeOptions = ReferrerTypeOptions;

    propertyIdControl!: AbstractControl;
    followUpTypeControl!: AbstractControl;
    followUpDateControl!: AbstractControl;
    remarksControl!: AbstractControl;

    mainFeatures: ProductFeatureItem[] = [
        { key: 'terrace', label: 'Terrace', icon: 'pi pi-building' },
        { key: 'planter', label: 'Planter', icon: 'pi pi-leaf' },
        { key: 'lobbyInBuilding', label: 'Lobby in Building', icon: 'pi pi-home' },
        { key: 'doubleGiazedWindows', label: 'Double Glazed Windows', icon: 'pi pi-window-maximize' },
        { key: 'centralAirCon', label: 'Central Air Conditioning', icon: 'pi pi-sun' },
        { key: 'electricityBackup', label: 'Electricity Backup', icon: 'pi pi-bolt' }
    ];

    communityFeatures: ProductFeatureItem[] = [
        { key: 'communitySpace', label: 'Community Space', icon: 'pi pi-users' },
        { key: 'businessCenter', label: 'Business Center', icon: 'pi pi-briefcase' },
        { key: 'conferenceRoom', label: 'Conference Room', icon: 'pi pi-comments' },
        { key: 'canteen', label: 'Canteen', icon: 'pi pi-apple' },
        { key: 'lawnOrGarden', label: 'Lawn or Garden', icon: 'pi pi-tree' },
        { key: 'waitingArea', label: 'Waiting Area', icon: 'pi pi-clock' }
    ];

    healthFeatures: ProductFeatureItem[] = [
        { key: 'gym', label: 'Gym', icon: 'pi pi-heart' },
        { key: 'swimmingPool', label: 'Swimming Pool', icon: 'pi pi-water' },
        { key: 'steamRoom', label: 'Steam Room', icon: 'pi pi-cloud' },
        { key: 'jacuzzi', label: 'Jacuzzi', icon: 'pi pi-wave' },
        { key: 'dayCareCenter', label: 'Day Care Center', icon: 'pi pi-baby' },
        { key: 'barbequeArea', label: 'Barbeque Area', icon: 'pi pi-fire' }
    ];

    securityFeatures: ProductFeatureItem[] = [
        { key: 'cctvSecurity', label: 'CCTV Security', icon: 'pi pi-video' },
        { key: 'fireExit', label: 'Fire Exit', icon: 'pi pi-sign-out' },
        { key: 'fireExtenguisher', label: 'Fire Extinguisher', icon: 'pi pi-shield' },
        { key: 'sprinkler', label: 'Sprinkler System', icon: 'pi pi-sparkles' },
        { key: 'guard', label: 'Security Guard', icon: 'pi pi-lock' },
        { key: 'visitorLog', label: 'Visitor Log', icon: 'pi pi-list' }
    ];

    getFeatureValue(key: keyof ProductFeaturesResponse): any {
        return this.propertyDetails.value()?.data?.features?.[key];
    }

    schedules = httpResource<ApiResponse<FollowUpSchedule[]>>(() => {
        return this.apiUrl(`follow-up?propertyId=${this.config.data.property.id}`);
    });

    propertyDetails = httpResource<ApiResponse<ProductDetailsResponse>>(() => {
        return this.apiUrl(`details?propertyId=${this.config.data.property.id}`);
    });

    constructor(
        private productService: ProductService,
        private messageService: MessageService,
        private fb: FormBuilder,
        public ref: DynamicDialogRef,
        public config: DynamicDialogConfig,
        public dialogService: DialogService,
        private sanitizer: DomSanitizer
    ) {
        this.property = config.data.property;
        console.log(' this.property  :', this.users);

        this.activities = config.data.property.activities.map((activity: OnboardActivity) => {
            return {
                ...activity,
                step: this.activitySteps.filter((s) => s.value == activity.status)[0]
            };
        });
    }

    ngOnInit() {}

    onEditPrice() {
        const dialogRef = this.dialogService.open(PriceAndCommission, {
            data: {
                propertyId: this.property.id,
                priceData: this.propertyDetails.value()?.data?.price
            }
        });

        dialogRef.onClose.subscribe((res) => {
            if (res) {
                this.propertyDetails.reload();
            }
        });
    }

    onRequestShoot() {
        const p = this.property;
        openMediaRequestForm(this.dialogService, undefined, { id: p.id, label: `House ${p.houseNo ?? ''}, ${p.road ?? ''}`.trim() });
    }

    onEditMedia() {
        const dialogRef = this.dialogService.open(PropertyMedia, {
            data: {
                propertyId: this.property.id,
                mediaData: this.propertyDetails.value()?.data?.mediaFiles
            }
        });

        dialogRef.onClose.subscribe((res) => {
            if (res) {
                this.propertyDetails.reload();
                // Since property images/thumbnail getters use propertyDetails hook automatically,
                // they will seamlessly reflect new data!
            }
        });
    }

    onAdd() {
        this.scheduleDialog.set(true);
        this.isFollowUpDone.set(false);
    }

    onCancel() {
        this.ref.close();
    }

    hideDialog() {
        this.scheduleDialog.set(false);
    }

    onScheduleUpdated() {
        this.schedules.reload();
    }

    onCompleteSchedule(schedule: any) {
        this.scheduleDialog.set(true);
        this.isFollowUpDone.set(true);
        this.selectedSchedule = schedule;
    }

    purposeLabel(purpose: string) {
        switch (purpose) {
            case this.purposeEnum.Sell:
                return 'For Sale';
            case this.purposeEnum.Rent:
                return 'For Rent';
            case this.purposeEnum.Land:
                return 'Land';
            default:
                return 'N/A';
        }
    }

    purposeColor(purpose: string) {
        switch (purpose) {
            case this.purposeEnum.Sell:
                return 'success';
            case this.purposeEnum.Rent:
                return 'info';
            case this.purposeEnum.Land:
                return 'warning';
            default:
                return 'secondary';
        }
    }

    onCall(phone: any): void {
        if (phone) {
            window.location.href = `tel:${phone}`;
        }
    }

    isInvalid(controlName: string) {
        return false;
    }

    get thumbnail() {
        const thumbnailFile = this.propertyDetails?.value()?.data.mediaFiles.find((m) => m.mediaType === FileType.Thumbnail);
        return thumbnailFile;
    }

    get images() {
        return this.propertyDetails?.value()?.data.mediaFiles.filter((m) => m.mediaType === FileType.Image && m.url !== 'undefined');
    }

    get videoUrls() {
        return this.propertyDetails
            ?.value()
            ?.data.mediaFiles.filter((m) => m.mediaType === FileType.Video && m.url !== 'undefined')
            .map((v) => this.sanitizeYouTubeUrl(v.url));
    }

    get floorPlan() {
        return this.propertyDetails?.value()?.data.mediaFiles.find((m) => m.mediaType === FileType.FloorPlan && m.url);
    }

    get mouFile() {
        return this.propertyDetails?.value()?.data.mediaFiles.filter((m) => m.mediaType === FileType.MouFile && m.url !== 'undefined');
    }

    getMediaUrl(filename: string) {
        return this.mediaUrl(filename);
    }

    isImage(file: string) {
        return /\.(jpg|jpeg|png|gif)$/i.test(file);
    }

    /** Private method to dynamically assign AbstractControl references */
    private assignControlReferences(): void {}

    sanitizeYouTubeUrl(url: string): SafeResourceUrl {
        const videoId = url.split('v=')[1];
        const embedUrl = `https://www.youtube.com/embed/${videoId}`;
        return this.sanitizer.bypassSecurityTrustResourceUrl(embedUrl);
    }

    async downloadBrochure() {
        this.isGeneratingPdf.set(true);
        try {
            const p = this.property;
            const details = this.propertyDetails.value()?.data;
            const pdf = new jsPDF({ orientation: 'portrait', unit: 'mm', format: 'a4' });
            const pageW = 210;
            const pageH = 297;
            const margin = 14;
            const contentW = pageW - margin * 2;
            let y = 0;

            const checkPage = (needed: number) => {
                if (y + needed > pageH - margin) {
                    pdf.addPage();
                    y = margin;
                }
            };

            const drawSectionHeader = (title: string) => {
                checkPage(15);
                // Modern accent bar
                pdf.setFillColor(34, 197, 94);
                pdf.rect(margin, y, 1.5, 7, 'F');

                pdf.setFontSize(12);
                pdf.setFont('helvetica', 'bold');
                pdf.setTextColor(31, 41, 55);
                pdf.text(title.toUpperCase(), margin + 4, y + 5.5);

                // Subtle underline
                pdf.setDrawColor(229, 231, 235);
                pdf.setLineWidth(0.2);
                pdf.line(margin, y + 8, margin + contentW, y + 8);

                y += 12;
            };

            const drawRow = (label: string, value: string | null | undefined) => {
                if (!value) return;
                checkPage(7);
                pdf.setFontSize(9.5);
                pdf.setFont('helvetica', 'bold');
                pdf.setTextColor(75, 85, 99);
                pdf.text(label + ':', margin + 2, y + 4);
                pdf.setFont('helvetica', 'normal');
                pdf.setTextColor(31, 41, 55);
                pdf.text(String(value), margin + 40, y + 4);
                y += 7;
            };

            const drawTwoColRows = (rows: { label: string; value: string | null | undefined }[]) => {
                const colW = contentW / 2;
                for (let i = 0; i < rows.length; i += 2) {
                    checkPage(7);
                    const left = rows[i];
                    const right = rows[i + 1];
                    pdf.setFontSize(9.5);
                    if (left) {
                        pdf.setFont('helvetica', 'bold');
                        pdf.setTextColor(75, 85, 99);
                        pdf.text(left.label + ':', margin + 2, y + 4);
                        pdf.setFont('helvetica', 'normal');
                        pdf.setTextColor(31, 41, 55);
                        pdf.text(String(left.value ?? '-'), margin + 30, y + 4);
                    }
                    if (right) {
                        pdf.setFont('helvetica', 'bold');
                        pdf.setTextColor(75, 85, 99);
                        pdf.text(right.label + ':', margin + colW + 2, y + 4);
                        pdf.setFont('helvetica', 'normal');
                        pdf.setTextColor(31, 41, 55);
                        pdf.text(String(right.value ?? '-'), margin + colW + 30, y + 4);
                    }
                    y += 7;
                }
            };

            // ── HEADER ──
            pdf.setFillColor(240, 253, 244);
            pdf.rect(0, 0, pageW, 45, 'F');
            pdf.setDrawColor(34, 197, 94);
            pdf.setLineWidth(0.5);
            pdf.line(margin, 44, pageW - margin, 44);

            pdf.setFontSize(22);
            pdf.setFont('helvetica', 'bold');
            pdf.setTextColor(31, 41, 55);
            pdf.text(p.propertyTypeName || 'Property Brochure', margin, 25);

            const purpose = p.purpose?.toString();
            // Status Badge (For Sale/Rent)
            const statusText = purpose === PurposeEnum.Sell ? 'For Sale' : 'For Rent';
            const statusW = pdf.getTextWidth(statusText) + 8;
            pdf.setFillColor(220, 252, 231);
            pdf.setDrawColor(187, 247, 208);
            pdf.roundedRect(pageW - margin - statusW, 18, statusW, 8, 2, 2, 'FD');
            pdf.setFontSize(9);
            pdf.setFont('helvetica', 'bold');
            pdf.setTextColor(21, 128, 61);
            pdf.text(statusText, pageW - margin - statusW / 2, 23.2, { align: 'center' });

            // Address line removed per request
            y = 35;

            // ── PRICE SECTION (Prominent) ──
            const price = details?.price?.offerPrice;
            const priceText = price ? `BDT ${Number(price).toLocaleString('en-BD')}` : 'Price: N/A';

            pdf.setFillColor(240, 253, 244);
            pdf.setDrawColor(34, 197, 94);
            pdf.setLineWidth(0.4);
            pdf.roundedRect(margin, y, contentW, 15, 2, 2, 'FD');

            pdf.setFontSize(14);
            pdf.setFont('helvetica', 'bold');
            pdf.setTextColor(21, 128, 61);
            pdf.text(priceText, margin + 5, y + 9.5);

            if (p.serviceCharge) {
                pdf.setFontSize(9);
                pdf.setFont('helvetica', 'normal');
                pdf.text(`+ Service Charge: BDT ${p.serviceCharge}`, margin + 5 + pdf.getTextWidth(priceText) + 10, y + 9.5);
            }

            y += 20;

            // Two column box layout for details
            const boxMargin = 4;
            const colW = contentW / 2 - boxMargin / 2;
            const rightX = margin + colW + boxMargin;

            // Helper for drawing content boxes
            const drawInfoBox = (title: string, x: number, yPos: number, w: number, h: number, fields: { label: string; value: string | null | undefined }[]) => {
                pdf.setDrawColor(229, 231, 235);
                pdf.setFillColor(255, 255, 255);
                pdf.setLineWidth(0.3);
                pdf.roundedRect(x, yPos, w, h, 3, 3, 'D');

                pdf.setFontSize(11);
                pdf.setFont('helvetica', 'bold');
                pdf.setTextColor(55, 65, 81);
                pdf.text(title, x + 5, yPos + 8);

                let fy = yPos + 16;
                const labelW = 25; // Fixed label width to prevent overlap
                pdf.setFontSize(9.5);
                fields.forEach((f) => {
                    if (!f.value) return;
                    pdf.setFont('helvetica', 'bold');
                    pdf.setTextColor(75, 85, 99);
                    pdf.text(`${f.label}:`, x + 5, fy);
                    pdf.setFont('helvetica', 'normal');
                    pdf.setTextColor(107, 114, 128);
                    pdf.text(String(f.value), x + 5 + labelW, fy);
                    fy += 6;
                });
            };

            // Property Overview & Building Details Row
            const rH = 45;
            const overviewFields = [
                { label: 'Type', value: p.propertyTypeName },
                { label: 'Size', value: p.size ? `${p.size} ${this.mouShortName.transform(p.measurementUnitId)}` : null },
                { label: 'Land Size', value: p.landSize ? `${p.landSize} ${this.mouShortName.transform(p.landMouUnitId)}` : null },
                { label: 'Facing', value: p.facing },
                { label: 'Road Size', value: p.roadSize ? `${p.roadSize} Feet` : null }
            ];
            drawInfoBox('Property Overview', margin, y, colW, rH, overviewFields);

            const buildingFields = [
                { label: 'Storied', value: p.buildingStoried ? (String(p.buildingStoried).includes('G+') ? p.buildingStoried : `G+ ${p.buildingStoried}`) : null },
                { label: 'Unit per Floor', value: p.unitPerFloor },
                { label: 'Available Floor', value: p.availableFloor },
                { label: 'Developer', value: p.developerName },
                { label: 'Handover Year', value: p.handoverYear ? new Date(p.handoverYear).getFullYear().toString() : null }
            ];
            drawInfoBox('Building Details', rightX, y, colW, rH, buildingFields);

            y += rH + boxMargin;

            // Property Highlights Card
            const rHighlightsH = 38;
            const highlightFields = [
                { label: 'Bedrooms', value: p.bedRoom },
                { label: 'Bathrooms', value: p.bathRoom },
                { label: 'Balcony', value: p.balcony },
                { label: 'Parking', value: p.parking },
                { label: 'Elevators', value: details?.features?.noOfElevator },
                { label: 'Servant Room', value: p.servantRoom ? 'Yes' : 'No' },
                { label: 'Titas Gas', value: p.titasGas ? 'Yes' : 'No' },
                { label: 'Electricity Backup', value: p.electricityBackup ? 'Yes' : 'No' }
            ];

            // Draw highlights in a 2-column format inside a single box for better UX
            pdf.setDrawColor(229, 231, 235);
            pdf.setFillColor(255, 255, 255);
            pdf.roundedRect(margin, y, contentW, rHighlightsH, 3, 3, 'D');

            pdf.setFontSize(11);
            pdf.setFont('helvetica', 'bold');
            pdf.setTextColor(55, 65, 81);
            pdf.text('PROPERTY SPECIFICATIONS', margin + 6, y + 9);

            let hy = y + 17;
            const labelColW = 35; // Fixed width for labels to prevent overlap
            for (let i = 0; i < highlightFields.length; i += 2) {
                const left = highlightFields[i];
                const right = highlightFields[i + 1];

                if (left) {
                    pdf.setFont('helvetica', 'bold');
                    pdf.setTextColor(75, 85, 99);
                    pdf.text(`${left.label}:`, margin + 6, hy);
                    pdf.setFont('helvetica', 'normal');
                    pdf.setTextColor(107, 114, 128);
                    pdf.text(String(left.value ?? 'N/A'), margin + 6 + labelColW, hy);
                }

                if (right) {
                    pdf.setFont('helvetica', 'bold');
                    pdf.setTextColor(75, 85, 99);
                    pdf.text(`${right.label}:`, margin + contentW / 2 + 6, hy);
                    pdf.setFont('helvetica', 'normal');
                    pdf.setTextColor(107, 114, 128);
                    pdf.text(String(right.value ?? 'N/A'), margin + contentW / 2 + 6 + labelColW, hy);
                }
                hy += 6;
            }

            y += rHighlightsH + 10;

            // ── REMARKS ──
            if (p.remarks) {
                drawSectionHeader('Remarks');
                pdf.setFontSize(9);
                pdf.setFont('helvetica', 'normal');
                pdf.setTextColor(107, 114, 128);
                const splitRemarks = pdf.splitTextToSize(p.remarks, contentW);
                pdf.text(splitRemarks, margin, y);
                y += splitRemarks.length * 5 + 5;
            }

            // ── FEATURES & AMENITIES ──
            const featuresByCategory = [
                ...this.mainFeatures.filter((f) => this.getFeatureValue(f.key)).map((f) => ({ label: f.label, color: [59, 130, 246] as [number, number, number], icon: 'pi-check' })),
                ...this.communityFeatures.filter((f) => this.getFeatureValue(f.key)).map((f) => ({ label: f.label, color: [34, 197, 94] as [number, number, number], icon: 'pi-check' })),
                ...this.healthFeatures.filter((f) => this.getFeatureValue(f.key)).map((f) => ({ label: f.label, color: [168, 85, 247] as [number, number, number], icon: 'pi-check' })),
                ...this.securityFeatures.filter((f) => this.getFeatureValue(f.key)).map((f) => ({ label: f.label, color: [249, 115, 22] as [number, number, number], icon: 'pi-check' }))
            ];

            if (featuresByCategory.length > 0) {
                drawSectionHeader('Features & Amenities');
                const cols = 2; // Using 2 columns for better readability with icons
                const colW = contentW / cols;
                const rowH = 10;

                for (let i = 0; i < featuresByCategory.length; i += cols) {
                    checkPage(rowH + 2);
                    for (let c = 0; c < cols; c++) {
                        const feat = featuresByCategory[i + c];
                        if (feat) {
                            const fx = margin + c * colW;
                            const fy = y;

                            // Icon Background Circle
                            pdf.setFillColor(feat.color[0], feat.color[1], feat.color[2]);
                            pdf.circle(fx + 4, fy + 4, 3, 'F');

                            // White Checkmark icon drawn with lines for reliability
                            pdf.setDrawColor(255, 255, 255);
                            pdf.setLineWidth(0.4);
                            pdf.line(fx + 2.8, fy + 4, fx + 3.8, fy + 5);
                            pdf.line(fx + 3.8, fy + 5, fx + 5.2, fy + 2.8);

                            // Feature Label
                            pdf.setTextColor(55, 65, 81);
                            pdf.setFontSize(10);
                            pdf.setFont('helvetica', 'normal');
                            pdf.text(feat.label, fx + 9, fy + 5);
                        }
                    }
                    y += rowH;
                }
                y += 5;
            }

            // ── IMAGES ──
            const mediaFiles = details?.mediaFiles ?? [];
            const thumbFile = mediaFiles.find((m) => m.mediaType === FileType.Thumbnail);
            const imageFiles = mediaFiles.filter((m) => m.mediaType === FileType.Image && m.url && m.url !== 'undefined').slice(0, 6);
            const floorPlanFile = mediaFiles.find((m) => m.mediaType === FileType.FloorPlan && m.url);

            // Build a same-origin proxy URL so fetch() is not blocked by CORS.
            // Angular CLI proxy.conf.json forwards:
            //   /media-proxy/uploads/* → https://propertyindexbd.com:8088/uploads/*
            //   /media-proxy/uploads/* → https://propertyindexbd.com:8088/uploads/*
            const proxyMediaUrl = (filename: string) => {
                if (!filename) return '';
                const cleanPath = filename.replace(/^\//, '');
                const isProduction = environment.production || window.location.hostname !== 'localhost';

                if (isProduction) {
                    // In production, use the absolute MEDIA_URL since Apache proxy is not available
                    const normalizedPath = cleanPath.startsWith('uploads/') ? cleanPath.substring(8) : cleanPath;
                    return `${MEDIA_URL}/${normalizedPath}`;
                }

                // Locally continue using the proxy
                if (cleanPath.startsWith('uploads/')) {
                    return `/media-proxy/${cleanPath}`;
                }
                return `/media-proxy/uploads/${cleanPath}`;
            };

            const loadImg = async (proxyUrl: string): Promise<{ base64: string; w: number; h: number } | null> => {
                if (!proxyUrl) return null;
                try {
                    const res = await fetch(proxyUrl);
                    if (!res.ok) {
                        console.warn(`Failed to fetch image: ${proxyUrl} (${res.status})`);
                        return null;
                    }
                    const blob = await res.blob();
                    const base64: string = await new Promise((resolve, reject) => {
                        const reader = new FileReader();
                        reader.onloadend = () => resolve(reader.result as string);
                        reader.onerror = reject;
                        reader.readAsDataURL(blob);
                    });
                    // Get natural dimensions
                    const dims = await new Promise<{ w: number; h: number }>((resolve) => {
                        const img = new Image();
                        img.onload = () => resolve({ w: img.naturalWidth, h: img.naturalHeight });
                        img.onerror = () => resolve({ w: 1, h: 1 });
                        img.src = base64;
                        // timeout 3s
                        setTimeout(() => resolve({ w: 1, h: 1 }), 3000);
                    });
                    return { base64, ...dims };
                } catch (err) {
                    console.error(`Error loading image ${proxyUrl}:`, err);
                    return null;
                }
            };

            // Helper: draw image maintaining aspect ratio within a max width
            const drawImg = (b64: string, natW: number, natH: number, x: number, yPos: number, maxW: number, maxH?: number) => {
                const ratio = natH / natW;
                let drawW = maxW;
                let drawH = drawW * ratio;
                if (maxH && drawH > maxH) {
                    drawH = maxH;
                    drawW = drawH / ratio;
                    x = x + (maxW - drawW) / 2; // centre horizontally if constrained
                }
                return { drawW, drawH };
            };

            // ── IMAGES: fixed uniform sizes ──
            const THUMB_H = 90; // thumbnail height mm
            const GALLERY_H = 60; // gallery image height mm
            const FLOOR_H = 110; // floor plan height mm

            // Draw thumbnail full width, fixed height
            if (thumbFile?.url) {
                const img = await loadImg(proxyMediaUrl(thumbFile.url));
                if (img) {
                    checkPage(THUMB_H + 15);
                    drawSectionHeader('Main Property Image');
                    pdf.addImage(img.base64, 'JPEG', margin, y, contentW, THUMB_H, undefined, 'FAST');
                    y += THUMB_H + 8;
                }
            }

            // Draw gallery: 2 per row, all same fixed size
            if (imageFiles.length > 0) {
                checkPage(GALLERY_H + 15);
                drawSectionHeader('Property Gallery');
                const imgW = (contentW - 5) / 2;
                for (let i = 0; i < imageFiles.length; i += 2) {
                    checkPage(GALLERY_H + 5);
                    const left = imageFiles[i];
                    const right = imageFiles[i + 1];
                    const [imgL, imgR] = await Promise.all([left ? loadImg(proxyMediaUrl(left.url)) : Promise.resolve(null), right ? loadImg(proxyMediaUrl(right.url)) : Promise.resolve(null)]);
                    if (imgL) pdf.addImage(imgL.base64, 'JPEG', margin, y, imgW, GALLERY_H, undefined, 'FAST');
                    if (imgR) pdf.addImage(imgR.base64, 'JPEG', margin + imgW + 5, y, imgW, GALLERY_H, undefined, 'FAST');
                    y += GALLERY_H + 5;
                }
                y += 5;
            }

            // Draw floor plan full width, fixed height
            if (floorPlanFile?.url) {
                const img = await loadImg(proxyMediaUrl(floorPlanFile.url));
                if (img) {
                    checkPage(FLOOR_H + 15);
                    drawSectionHeader('Floor Plan');
                    pdf.addImage(img.base64, 'JPEG', margin, y, contentW, FLOOR_H, undefined, 'FAST');
                    y += FLOOR_H + 10;
                }
            }

            // ── FOOTER ──
            const totalPages = (pdf as any).internal.getNumberOfPages();
            for (let pg = 1; pg <= totalPages; pg++) {
                pdf.setPage(pg);
                pdf.setFontSize(8);
                pdf.setFont('helvetica', 'normal');
                pdf.setTextColor(156, 163, 175);
                pdf.text(`Page ${pg} of ${totalPages}`, pageW / 2, pageH - 6, { align: 'center' });
                pdf.text('Property Index BD', margin, pageH - 6);
            }

            pdf.save(`Brochure_${p.propertyTypeName}_${p.id}.pdf`);
        } catch (error) {
            console.error('Error generating PDF', error);
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to generate brochure' });
        } finally {
            this.isGeneratingPdf.set(false);
        }
    }
}
