import { CommonModule } from '@angular/common';
import { Component, computed, effect, inject, input, OnDestroy, output, signal, untracked } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { DrawerModule } from 'primeng/drawer';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { ProgressBarModule } from 'primeng/progressbar';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';

import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { MasterDataStore } from '@/store/master/master-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { AMENITY_LABELS, PersonOption, SETTABLE_STATUSES, SubmissionDetail as Detail, SubmissionStatus, levelLabel, levelSeverity, nextAction, sourceLabel, statusLabel, statusSeverity } from '../../models/submission.model';
import { SubmissionService } from '../../services/submission.service';

const FACINGS = ['North', 'South', 'East', 'West', 'North-East', 'North-West', 'South-East', 'South-West'];

/** Right-hand drawer with everything staff need to work one public submission. */
@Component({
    selector: 'app-submission-detail',
    imports: [CommonModule, FormsModule, ReactiveFormsModule, ButtonModule, CheckboxModule, DatePickerModule, DialogModule, DrawerModule, InputNumberModule, InputTextModule, MessageModule, ProgressBarModule, SelectModule, SkeletonModule, TagModule, TextareaModule, BdtAmountPipe],
    providers: [MessageService],
    templateUrl: './submission-detail.html'
})
export class SubmissionDetail implements OnDestroy {
    private service = inject(SubmissionService);
    private router = inject(Router);
    private messages = inject(MessageService);
    private fb = inject(FormBuilder);
    master = inject(MasterDataStore);
    menuStore = inject(MenuStore);

    id = input.required<number>();
    agents = input<{ id: number; label: string }[]>([]);
    closed = output<void>();
    changed = output<void>();

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    sourceLabel = sourceLabel;
    statusLabel = statusLabel;
    statusSeverity = statusSeverity;
    levelLabel = levelLabel;
    levelSeverity = levelSeverity;
    nextAction = nextAction;
    amenityLabel = (k: string) => AMENITY_LABELS[k] ?? k;
    statusOptions = SETTABLE_STATUSES;
    facingOptions = FACINGS;

    today = new Date();
    visible = signal(true);
    detail = signal<Detail | null>(null);
    loading = signal(true);
    error = signal<string | null>(null);
    busy = signal(false);

    editing = signal(false);
    rejectOpen = signal(false);
    rejectReason = signal('');

    assignee = signal<number | null>(null);
    noteText = signal('');
    contacted = signal(true);
    nextCall = signal<Date | null>(null);
    newStatus = signal<SubmissionStatus | null>(null);

    /** Hand-off to a product person (call center). */
    private personsRequested = false;
    productPersons = signal<PersonOption[]>([]);
    onboardingPerson = signal<number | null>(null);
    onboardingNote = signal('');
    canSendOnboarding = computed(() => this.menuStore.hasPermission(ContentKeyEnum.PropertySubmissionSendOnboarding, PermissionEnum.Write) && this.s() !== null && !['Converted', 'Rejected', 'Duplicate'].includes(this.s()!.status));

    photos = signal<{ id: number; url: string; name: string | null }[]>([]);

    s = computed(() => this.detail()?.submission ?? null);
    isClosedOut = computed(() => this.s()?.status === 'Converted');
    canWrite = computed(() => (this.menuStore.hasPermission(ContentKeyEnum.PropertySubmissions, PermissionEnum.Write) || this.menuStore.hasPermission(ContentKeyEnum.SubmissionFollowUp, PermissionEnum.Write)) && !this.isClosedOut());
    canReject = computed(() => (this.menuStore.hasPermission(ContentKeyEnum.PropertySubmissions, PermissionEnum.Delete) || this.menuStore.hasPermission(ContentKeyEnum.SubmissionFollowUp, PermissionEnum.Write)) && !this.isClosedOut());
    canAssign = computed(() => this.menuStore.hasPermission(ContentKeyEnum.PropertySubmissionAssign, PermissionEnum.Write) && !this.isClosedOut());
    /** The inbox team converts any submission; a product person converts the ones sent to them. */
    canConvert = computed(() => (this.menuStore.hasPermission(ContentKeyEnum.PropertySubmissionConvert, PermissionEnum.Write) || (this.menuStore.hasPermission(ContentKeyEnum.OnboardingTasks, PermissionEnum.Write) && this.s()?.onboarding_assignee_id != null)) && this.s() !== null && this.s()!.status !== 'Converted' && this.s()!.status !== 'Rejected');

    propertyTypes = computed(() => this.master.items().propertyTypes.map((p) => ({ id: p.id, label: p.name })));
    areas = computed(() => this.master.items().areas.map((a) => ({ id: a.id, label: a.name, cityId: a.cityId })));
    units = computed(() => this.master.items().measurementUnits.map((u) => ({ id: u.id, label: u.name })));

    whatsappLink = computed(() => {
        const n = (this.s()?.whatsapp || this.s()?.phone || '').replace(/\D/g, '');
        return n ? `https://wa.me/${n.startsWith('0') ? '88' + n : n}` : null;
    });

    form = this.fb.group({
        name: [''],
        whatsapp: [''],
        email: [''],
        property_type_id: [null as number | null],
        area_id: [null as number | null],
        location_text: [''],
        address: [''],
        size: [null as number | null],
        measurement_unit_id: [null as number | null],
        price: [null as number | null],
        bedrooms: [null as number | null],
        bathrooms: [null as number | null],
        balconies: [null as number | null],
        floor: [''],
        facing: [null as string | null],
        description: ['']
    });

    private objectUrls: string[] = [];
    /** Photos whose file could not be fetched (missing on the server, or no permission). */
    failedPhotos = signal(0);

    constructor() {
        effect(() => {
            const id = this.id();
            this.load(id);
        });
        effect(() => {
            if (this.canSendOnboarding()) untracked(() => this.loadProductPersons());
        });
    }

    ngOnDestroy(): void {
        this.revokePhotos();
    }

    private revokePhotos() {
        this.objectUrls.forEach((u) => URL.revokeObjectURL(u));
        this.objectUrls = [];
    }

    load(id = this.id(), quiet = false) {
        if (!quiet) this.loading.set(true);
        this.error.set(null);
        this.service.get(id).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.detail.set(res.data);
                    this.assignee.set(res.data.submission.assigned_to);
                    this.newStatus.set(null);
                    if (!quiet) this.loadPhotos(res.data);
                } else this.error.set(res.message || 'Could not load this submission');
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(err?.status === 403 ? "You don't have permission to view this submission." : err?.error?.message || 'Could not load this submission');
                this.loading.set(false);
            }
        });
    }

    private loadPhotos(d: Detail) {
        this.revokePhotos();
        this.photos.set([]);
        this.failedPhotos.set(0);
        for (const img of d.images) {
            this.service.image(d.submission.id, img.id).subscribe({
                next: (blob) => {
                    const url = URL.createObjectURL(blob);
                    this.objectUrls.push(url);
                    this.photos.update((p) => [...p, { id: img.id, url, name: img.name }]);
                },
                error: () => this.failedPhotos.update((n) => n + 1)
            });
        }
    }

    close() {
        this.visible.set(false);
        this.closed.emit();
    }

    // ── Edit ──
    startEdit() {
        const s = this.s();
        if (!s) return;
        this.form.reset({
            name: s.name,
            whatsapp: s.whatsapp ?? '',
            email: s.email ?? '',
            property_type_id: s.property_type_id,
            area_id: s.area_id,
            location_text: s.location_text ?? '',
            address: s.address ?? '',
            size: s.size,
            measurement_unit_id: s.measurement_unit_id,
            price: s.price,
            bedrooms: s.bedrooms,
            bathrooms: s.bathrooms,
            balconies: s.balconies,
            floor: s.floor ?? '',
            facing: s.facing,
            description: s.description ?? ''
        });
        this.editing.set(true);
    }

    saveEdit() {
        const s = this.s();
        if (!s) return;
        const v = this.form.getRawValue();
        // Send only what changed so the audit trail stays meaningful and nothing is blanked by accident.
        const patch: Record<string, unknown> = {};
        const cmp = (key: string, cur: unknown, next: unknown) => {
            if ((cur ?? '') !== (next ?? '')) patch[key] = next ?? '';
        };
        cmp('name', s.name, v.name);
        cmp('whatsapp', s.whatsapp, v.whatsapp);
        cmp('email', s.email, v.email);
        cmp('location_text', s.location_text, v.location_text);
        cmp('address', s.address, v.address);
        cmp('floor', s.floor, v.floor);
        cmp('facing', s.facing, v.facing);
        cmp('description', s.description, v.description);
        for (const k of ['property_type_id', 'area_id', 'size', 'measurement_unit_id', 'price', 'bedrooms', 'bathrooms', 'balconies'] as const) {
            if ((s[k] ?? null) !== (v[k] ?? null) && v[k] != null) patch[k] = v[k];
        }
        if (v.area_id && v.area_id !== s.area_id) patch['city_id'] = this.areas().find((a) => a.id === v.area_id)?.cityId;
        if (Object.keys(patch).length === 0) {
            this.editing.set(false);
            return;
        }
        this.run(this.service.update(s.id, patch), 'Details updated', () => this.editing.set(false));
    }

    // ── Actions ──
    assign() {
        const s = this.s();
        if (!s) return;
        this.run(this.service.assign(s.id, this.assignee()), this.assignee() ? 'Assigned' : 'Unassigned');
    }

    addNote() {
        const s = this.s();
        const text = this.noteText().trim();
        if (!s || (!text && !this.contacted())) return;
        const next = this.nextCall()?.getTime() ?? null;
        this.run(this.service.addNote(s.id, text, this.contacted(), next), 'Saved', () => {
            this.noteText.set('');
            this.nextCall.set(null);
        });
    }

    /** Loads the product-person list the first time the send-to-onboarding box is needed. */
    private loadProductPersons() {
        if (this.personsRequested) return;
        this.personsRequested = true;
        this.service.productPersons().subscribe({ next: (r) => this.productPersons.set(r.data ?? []), error: () => this.productPersons.set([]) });
    }

    sendToOnboarding() {
        const s = this.s();
        const who = this.onboardingPerson();
        if (!s || !who) return;
        this.run(this.service.sendToOnboarding(s.id, who, this.onboardingNote().trim() || undefined), 'Sent to onboarding. The product person has been notified.', () => {
            this.onboardingPerson.set(null);
            this.onboardingNote.set('');
        });
    }

    applyStatus() {
        const s = this.s();
        const st = this.newStatus();
        if (!s || !st) return;
        this.run(this.service.setStatus(s.id, st), 'Status updated');
    }

    confirmReject() {
        const s = this.s();
        const reason = this.rejectReason().trim();
        if (!s || !reason) return;
        this.run(this.service.reject(s.id, reason), 'Submission rejected', () => {
            this.rejectOpen.set(false);
            this.rejectReason.set('');
        });
    }

    /** Opens the existing DC form pre-filled from this submission. Saving that form performs the conversion. */
    convert() {
        const s = this.s();
        if (!s) return;
        this.router.navigate(['/product/data-collector/add'], { queryParams: { fromSubmission: s.id } });
    }

    openProperty() {
        const id = this.s()?.converted_product_id;
        if (id) this.router.navigate(['/product/data-collector/edit', id]);
    }

    private run(req: ReturnType<SubmissionService['assign']> | ReturnType<SubmissionService['update']> | ReturnType<SubmissionService['sendToOnboarding']>, okMessage: string, after?: () => void) {
        this.busy.set(true);
        (req as any).subscribe({
            next: (res: { success: boolean; message?: string }) => {
                this.busy.set(false);
                if (res.success) {
                    this.messages.add({ severity: 'success', summary: 'Done', detail: okMessage });
                    after?.();
                    this.load(this.id(), true);
                    this.changed.emit();
                } else this.messages.add({ severity: 'error', summary: 'Not saved', detail: res.message || 'Something went wrong' });
            },
            error: (err: any) => {
                this.busy.set(false);
                this.messages.add({ severity: 'error', summary: 'Error', detail: err?.status === 403 ? "You don't have permission to do that." : err?.error?.message || 'Something went wrong' });
            }
        });
    }

    /** Readable name for a history type (the API sends the enum name). */
    historyLabel(type: string) {
        return ({ SentToOnboarding: 'Sent to onboarding', StatusChanged: 'Status changed', DuplicateFlagged: 'Possible duplicate', ImageAdded: 'Photo added' } as Record<string, string>)[type] ?? type;
    }

    historyIcon(type: string) {
        return (
            { Created: 'pi pi-plus-circle', Assigned: 'pi pi-user', StatusChanged: 'pi pi-flag', Contacted: 'pi pi-phone', Note: 'pi pi-comment', Updated: 'pi pi-pencil', DuplicateFlagged: 'pi pi-clone', Converted: 'pi pi-check-circle', Rejected: 'pi pi-times-circle', SentToOnboarding: 'pi pi-send' } as Record<string, string>
        )[type] ?? 'pi pi-circle';
    }
}
