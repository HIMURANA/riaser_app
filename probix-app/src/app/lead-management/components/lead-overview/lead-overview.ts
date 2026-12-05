import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';
import { LeadOverviewTab, LeadReadOnlyReason } from '@/lead-management/models/lead.model';
import { ConstructionStatusOptions, FollowUpTypeOptions, ProductFeaturesResponse, PurposeEnum } from '@/product/models/product.model';
import { ActivityThread, LEAD_THREAD_STEPS, firstAssignNote } from '@/shared/components/activity-thread/activity-thread';
import { maxFileSize } from '@/shared/constants/util.constant';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { LeadSourcePipe } from '@/shared/pipes/lead-source.pipe';
import { MasterDataStore } from '@/store/master/master-data.store';
import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DialogService, DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { MessageModule } from 'primeng/message';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ScheduleDialogComponent } from '../schedule-dialog/schedule-dialog.component';

const API_BASE = environment.apiBaseUrl;
const MEDIA_URL = environment.mediaUrl;

export type ProductFeatureItem = {
    key: keyof ProductFeaturesResponse;
    label: string;
    icon: string;
};

export interface FilePreview {
    url: string;
    type: string; // MIME type (image/png, application/pdf, etc.)
}

interface DetailField {
    label: string;
    icon: string;
    value: string | null;
    /** Set for yes/no facts (null = not answered). */
    bool?: boolean | null;
    wide?: boolean;
}

interface DetailSection {
    title: string;
    icon: string;
    fields: DetailField[];
}

const STEP_MAP = LEAD_THREAD_STEPS;

/**
 * Everything about one lead in one window: a conversation of follow-ups and stage changes (what was planned, what came of
 * it, what is late) and the lead's full information. Opened as a dialog with { leadId, readOnly?, readOnlyReason? }.
 */
@Component({
    selector: 'app-lead-overview',
    imports: [CommonModule, FormsModule, ButtonModule, CardModule, MessageModule, TagModule, TooltipModule, LeadSourcePipe, ActivityThread, ScheduleDialogComponent],
    templateUrl: './lead-overview.html',
    styleUrl: './lead-overview.scss'
})
export class LeadOverview {
    menuStore = inject(MenuStore);
    usersStore = inject(UsersStore);
    masterDataStore = inject(MasterDataStore);
    private userRoleStore = inject(UserRoleStore);
    config = inject(DynamicDialogConfig);
    ref = inject(DynamicDialogRef);
    private sanitizer = inject(DomSanitizer);
    private messageService = inject(MessageService);

    /** Client card shows only name + occupation until it is clicked. */
    clientExpanded = signal(false);

    apiUrl = (path: string) => `${API_BASE}/lead/${path}`;
    mediaUrl = (path: string) => `${MEDIA_URL}/${path}`;
    fakeUploadUrl = `${API_BASE}/attachment/fake-upload`;
    defaultNoImg = '/images/media/no-image.png';

    maxFileSize = maxFileSize;

    scheduleDialog = signal(false);
    isFollowUpDone = signal(false);
    isLoading = signal(false);

    followUpTypeOptions = FollowUpTypeOptions;
    stepMap = STEP_MAP;

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    purposeEnum = PurposeEnum;

    activities: any[] = [];

    leadOverviewTab = LeadOverviewTab;
    activeTab: LeadOverviewTab = LeadOverviewTab.ActivitiesSchedule;

    lead: any;
    selectedSchedule: any;

    leadDetails = httpResource<ApiResponse<any>>(() => this.apiUrl(`details?leadId=${this.config.data.leadId}`));

    /** Voice note the call center recorded when it made this lead from a form query (private file, fetched with the login token). */
    hasVoiceNote = computed(() => !!(this.leadDetails.value()?.data?.hasVoiceNote ?? this.leadDetails.value()?.data?.HasVoiceNote));
    voiceNote = httpResource.blob(() => (this.hasVoiceNote() ? this.apiUrl(`${this.config.data.leadId}/voice-note`) : undefined));
    private voiceUrlCache: string | null = null;
    voiceNoteUrl = computed(() => {
        const blob = this.voiceNote.hasValue() ? this.voiceNote.value() : undefined;
        if (this.voiceUrlCache) URL.revokeObjectURL(this.voiceUrlCache);
        this.voiceUrlCache = blob ? URL.createObjectURL(blob) : null;
        return this.voiceUrlCache;
    });
    private voiceCleanup = inject(DestroyRef).onDestroy(() => {
        if (this.voiceUrlCache) URL.revokeObjectURL(this.voiceUrlCache);
    });

    /** Follow-ups as the server sent them (open and finished). */
    schedules = computed<any[]>(() => this.leadDetails.value()?.data?.schedules ?? this.leadDetails.value()?.data?.Schedules ?? []);

    /** The list that opened this window says whether the signed-in seller may only look ("missed" / "transferred"). */
    private readOnlyReason = this.config.data?.readOnlyReason as LeadReadOnlyReason | undefined;

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.LeadFollowUp, PermissionEnum.Write) && !this.config.data?.readOnly);
    canSeePhone = computed(() => this.menuStore.hasPermission(ContentKeyEnum.LeadFollowUp, PermissionEnum.Write));

    lockedText = computed(() => {
        if (this.readOnlyReason === 'missed') return 'View only: the first follow-up deadline was missed. A manager has to reassign this lead before you can work on it again.';
        if (this.readOnlyReason === 'transferred') return 'View only: this lead was transferred to someone else.';
        if (this.readOnlyReason === 'junk_requested') return 'View only: you asked to junk this lead. The call center will approve the junk or reassign it.';
        return '';
    });

    initials = computed(() =>
        (this.lead?.clientInformation?.fullName ?? '?')
            .split(/\s+/)
            .filter(Boolean)
            .slice(0, 2)
            .map((p: string) => p[0]?.toUpperCase())
            .join('')
    );

    ownerName = computed(() => {
        const id = this.lead?.leadAssign?.assignTo;
        return id ? (this.usersStore.users().find((u) => u.user?.id === id)?.user?.name ?? '') : '';
    });

    /** The note the lead was first assigned with, pinned above the conversation. */
    pinnedNote: ReturnType<typeof firstAssignNote> = null;

    stageLabel = computed(() => {
        const s = this.lead?.latestLeadActivity?.status;
        return s && s > 3 ? (STEP_MAP[s]?.label ?? '') : '';
    });

    purposeClass = computed(() => {
        const p = String(this.lead?.clientRequirement?.purpose);
        return p === PurposeEnum.Sell ? 'sale' : p === PurposeEnum.Rent ? 'rent' : p === PurposeEnum.Land ? 'land' : '';
    });

    constructor() {
        this.userRoleStore.load();
        effect(() => {
            this.lead = this.leadDetails.value()?.data?.lead;
            this.activities = this.leadDetails.value()?.data?.leadActivities ?? [];
            this.pinnedNote = firstAssignNote(this.activities, this.lead?.comment);
        });
    }

    onScheduleUpdated() {
        this.leadDetails.reload();
    }

    onAdd() {
        this.selectedSchedule = undefined;
        this.scheduleDialog.set(true);
        this.isFollowUpDone.set(false);
    }

    onCancel() {
        this.ref.close();
    }

    onCompleteSchedule(schedule: any) {
        this.scheduleDialog.set(true);
        this.isFollowUpDone.set(true);

        this.selectedSchedule = schedule;
    }

    // ---- Lead info tab: full client + requirement details ---------------------------------------------
    private bdt = new BdtAmountPipe();

    private hasValue(v: unknown): boolean {
        return v !== null && v !== undefined && String(v).trim() !== '' && String(v).trim() !== '0';
    }

    private text(v: unknown): string | null {
        return this.hasValue(v) ? String(v).trim() : null;
    }

    private range(min: unknown, max: unknown, suffix = ''): string | null {
        const a = this.text(min);
        const b = this.text(max);
        if (a && b) return a === b ? `${a}${suffix}` : `${a} – ${b}${suffix}`;
        if (a) return `From ${a}${suffix}`;
        if (b) return `Up to ${b}${suffix}`;
        return null;
    }

    private money(v: unknown): string | null {
        const n = Number(String(v ?? '').replace(/,/g, ''));
        return this.hasValue(v) && !isNaN(n) && n > 0 ? this.bdt.transform(n) : null;
    }

    private moneyRange(min: unknown, max: unknown, suffix = ''): string | null {
        const a = this.money(min);
        const b = this.money(max);
        if (a && b) return `৳ ${a} – ৳ ${b}${suffix}`;
        if (a) return `From ৳ ${a}${suffix}`;
        if (b) return `Up to ৳ ${b}${suffix}`;
        return null;
    }

    private yesNo(v: boolean | null | undefined): { bool: boolean | null } {
        return { bool: v === null || v === undefined ? null : !!v };
    }

    private unitName(id: number | null | undefined): string {
        return id ? (this.masterDataStore.items().measurementUnits.find((u) => u.id == id)?.shortName ?? '') : '';
    }

    /** Details shown when the client card is opened (name and occupation are already in its header). */
    clientDetailFields(): DetailField[] {
        return this.clientFields().filter((f) => f.label !== 'Full name' && f.label !== 'Occupation');
    }

    clientFields(): DetailField[] {
        const c = this.lead?.clientInformation;
        if (!c) return [];
        const canSeePrivate = this.menuStore.hasPermission(this.contentKeyEnum.LeadFollowUp, this.permissionEnum.Write);
        const dob = c.dateOfBirth ? new Date(c.dateOfBirth).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' }) : null;
        const fields: DetailField[] = [
            { label: 'Full name', icon: 'pi pi-user', value: this.text(c.fullName) },
            { label: 'Gender', icon: 'pi pi-id-card', value: this.text(c.gender) },
            { label: 'Date of birth', icon: 'pi pi-calendar', value: dob },
            { label: 'Occupation', icon: 'pi pi-briefcase', value: this.text(c.occupation) },
            { label: 'Company', icon: 'pi pi-building', value: this.text(c.companyName) },
            { label: 'Designation', icon: 'pi pi-star', value: this.text(c.designation) },
            { label: 'Email', icon: 'pi pi-envelope', value: this.text(c.email) },
            { label: 'Overseas country', icon: 'pi pi-globe', value: this.text(c.overseasCountry) },
            { label: 'Home address', icon: 'pi pi-home', value: this.text(c.address), wide: true },
            { label: 'Office address', icon: 'pi pi-map', value: this.text(c.officeAddress), wide: true }
        ];
        if (canSeePrivate) {
            fields.push({ label: 'Alternative phone', icon: 'pi pi-phone', value: this.text(c.alternativePhone) }, { label: 'Govt. ID (NID)', icon: 'pi pi-id-card', value: this.text(c.govtId) }, { label: 'Passport no.', icon: 'pi pi-book', value: this.text(c.passportNo) });
        }
        return fields;
    }

    requirementSections(): DetailSection[] {
        const r = this.lead?.clientRequirement;
        if (!r) return [];
        const purpose = String(r.purpose);
        const isRent = purpose === this.purposeEnum.Rent;
        const constructionLabel = ConstructionStatusOptions.find((o) => o.value === String(r.constructionStatus))?.label ?? null;
        const unit = this.unitName(r.measurementUnitId);
        const productType = r.productType === 1 ? 'Primary (new from developer)' : r.productType === 2 ? 'Secondary (resale)' : null;

        const sections: DetailSection[] = [
            {
                title: 'What they are looking for',
                icon: 'pi pi-search',
                fields: [
                    { label: 'Purpose', icon: 'pi pi-tag', value: this.purposeLabel(purpose) === 'N/A' ? null : this.purposeLabel(purpose) },
                    { label: 'Property type', icon: 'pi pi-home', value: this.text(r.propertyTypeName) },
                    { label: 'Product type', icon: 'pi pi-box', value: productType },
                    { label: 'Construction status', icon: 'pi pi-wrench', value: constructionLabel }
                ]
            },
            {
                title: 'Preferred location',
                icon: 'pi pi-map-marker',
                fields: [
                    { label: 'City', icon: 'pi pi-building', value: this.text(r.cityName) },
                    { label: 'Area', icon: 'pi pi-map', value: this.text(r.areaName) },
                    { label: 'Sector / zone', icon: 'pi pi-compass', value: this.text(r.zone) }
                ]
            },
            {
                title: 'Size & budget',
                icon: 'pi pi-wallet',
                fields: [
                    { label: 'Size', icon: 'pi pi-arrows-alt', value: this.range(r.minSize, r.maxSize, unit ? ` ${unit}` : '') },
                    { label: isRent ? 'Budget (per month)' : 'Budget', icon: 'pi pi-money-bill', value: this.moneyRange(r.minBudget, r.maxBudget, isRent ? ' / month' : '') },
                    { label: 'Facing', icon: 'pi pi-sun', value: this.text(r.facing) }
                ]
            },
            {
                title: 'Rooms & facilities',
                icon: 'pi pi-th-large',
                fields: [
                    { label: 'Bedrooms', icon: 'pi pi-moon', value: this.text(r.bedRoom) },
                    { label: 'Bathrooms', icon: 'pi pi-truck', value: this.text(r.bathRoom) },
                    { label: 'Balconies', icon: 'pi pi-table', value: this.text(r.balcony) },
                    { label: 'Parking', icon: 'pi pi-car', value: this.text(r.parking) },
                    { label: 'Servant room', icon: 'pi pi-users', value: null, ...this.yesNo(r.servantRoom) },
                    { label: 'Servant bathroom', icon: 'pi pi-users', value: null, ...this.yesNo(r.servantBath) },
                    { label: 'Titas gas', icon: 'pi pi-bolt', value: null, ...this.yesNo(r.titasGas) }
                ]
            }
        ];

        if (isRent) {
            const move = r.timeOfRent && Number(r.timeOfRent) > 0 ? new Date(Number(r.timeOfRent)).toLocaleDateString('en-GB', { month: 'long', year: 'numeric' }) : null;
            sections.push({
                title: 'Rent details',
                icon: 'pi pi-key',
                fields: [
                    { label: 'Move-in month', icon: 'pi pi-calendar', value: move },
                    { label: 'Tenant is a bachelor', icon: 'pi pi-user', value: null, ...this.yesNo(r.isBachelor) },
                    { label: 'Family members', icon: 'pi pi-users', value: this.text(r.familyMember) }
                ]
            });
        }
        return sections;
    }

    /** How many requirement details were filled in when the lead was created (yes/no answers count once answered). */
    requirementCompleteness(): { filled: number; total: number; pct: number } {
        const fields = this.requirementSections().flatMap((s) => s.fields);
        const filled = fields.filter((f) => !!f.value || (f.bool !== undefined && f.bool !== null)).length;
        return { filled, total: fields.length, pct: fields.length ? Math.round((filled / fields.length) * 100) : 0 };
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

    getMediaUrl(filename: string) {
        return this.mediaUrl(filename);
    }

    isImage(file: any): boolean {
        if (!file) return false;

        // Blob preview URL
        if (typeof file === 'string' && file.startsWith('blob:')) {
            return true;
        }

        // Normal URL or filename
        if (typeof file === 'string') {
            const clean = file.split('?')[0];
            return /\.(jpg|jpeg|png|gif)$/i.test(clean);
        }

        return file.type.startsWith('image/');
    }

    sanitizeYouTubeUrl(url: string): SafeResourceUrl {
        const videoId = url.split('v=')[1];
        const embedUrl = `https://www.youtube.com/embed/${videoId}`;
        return this.sanitizer.bypassSecurityTrustResourceUrl(embedUrl);
    }
}

/** Opens the lead overview window. Pass the list row's read-only flags so a seller who may only look sees it that way. */
export function openLeadOverview(dialog: DialogService, leadId: number | string, view?: { isReadOnly?: boolean; readOnlyReason?: LeadReadOnlyReason }) {
    return dialog.open(LeadOverview, {
        data: { leadId: String(leadId), readOnly: !!view?.isReadOnly, readOnlyReason: view?.readOnlyReason ?? null },
        modal: true,
        showHeader: false,
        dismissableMask: true,
        width: '64rem',
        style: { 'max-width': '96vw', 'max-height': '92vh', overflow: 'hidden' },
        contentStyle: { padding: '0', overflow: 'hidden' },
        breakpoints: { '768px': '98vw' }
    });
}
