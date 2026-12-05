import { MenuStore } from '@/store/user/menu.store';
import { AccessKeyEnum } from '@/core/models/permission.model';
import { Component, ElementRef, EventEmitter, Input, OnChanges, OnInit, Output, ViewChild, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { CommonModule } from '@angular/common';

import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { MessageModule } from 'primeng/message';
import { ImageModule } from 'primeng/image';
import { FileUploadModule, FileUploadHandlerEvent } from 'primeng/fileupload';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { TooltipModule } from 'primeng/tooltip';

import { LeadService } from '@/lead-management/services/lead.service';
import { ProductService } from '@/product/services/product.service';
import { MessageService } from 'primeng/api';
import { OptionLabelPipe } from '@/shared/pipes/option-label.pipe';
import { FollowUpTypeEnum, FollowUpTypeOptions } from '@/product/models/product.model';
import { ProductPicker } from '@/shared/components/product-picker/product-picker';
import { maxFileSize } from '@/shared/constants/util.constant';
import { environment } from '@/environments/environment';
import { finalize, switchMap, of } from 'rxjs';
import { ApiResponse } from '@/store/master/master.interface';
import { LeadActivityStatus, LeadSchedule } from '@/lead-management/models/lead.model';
import { UsersStore } from '@/store/user/users.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { Observable } from 'rxjs';
import { propertyTypeNamePipe } from '@/shared/pipes/property-type-name.pipe';
import { PurposeOptions } from '@/product/models/product.model';
import { ActivityThread, LEAD_THREAD_STEPS, firstAssignNote } from '@/shared/components/activity-thread/activity-thread';

const API_BASE = environment.apiBaseUrl;

export interface FilePreview {
    url: string;
    type: string;
}

@Component({
    selector: 'app-schedule-dialog',
    standalone: true,
    imports: [CommonModule, FormsModule, ReactiveFormsModule, OptionLabelPipe, DialogModule, ButtonModule, TagModule, TextareaModule, MessageModule, ImageModule, FileUploadModule, SelectModule, DatePickerModule, TooltipModule, propertyTypeNamePipe, ActivityThread, ProductPicker],
    templateUrl: './schedule-dialog.component.html',
    styleUrl: './schedule-dialog.component.scss'
})
export class ScheduleDialogComponent implements OnInit, OnChanges {
    private readonly menuStore = inject(MenuStore);
    @Input() visible = false;
    @Output() visibleChange = new EventEmitter<boolean>();

    @Input() leadId?: number;
    @Input() propertyId?: number;
    @Input() isFollowUpDone = false;
    @Input() selectedSchedule: any;

    @Output() updated = new EventEmitter<void>();

    private fb = inject(FormBuilder);
    private leadService = inject(LeadService);
    private productService = inject(ProductService);
    private messageService = inject(MessageService);
    private usersStore = inject(UsersStore);
    private userRoleStore = inject(UserRoleStore);

    /** Sales advisor (pool_sales_advisor): may not junk a lead, only ask for it, and must keep a follow-up planned. */
    isSeller = computed(() => {
        return this.menuStore.inPool(AccessKeyEnum.PoolSalesAdvisor);
    });

    fakeUploadUrl = `${API_BASE}/attachment/fake-upload`;
    maxFileSize = maxFileSize;
    followUpTypeOptions = FollowUpTypeOptions;

    isLoading = signal(false);
    isUploading = signal(false);

    // Follow-up history (shown like a chat)
    /** Basic client info + requirement (lead) or basic property info (property), shown above the conversation. */
    lead = signal<any>(null);
    leadActivities = signal<any[]>([]);
    threadSteps = LEAD_THREAD_STEPS;
    pinnedNote = computed(() => firstAssignNote(this.leadActivities(), this.lead()?.comment));
    product = signal<any>(null);
    purposeOptions = PurposeOptions;
    history = signal<any[]>([]);
    historyLoading = signal(false);
    now = Date.now();
    minDate = new Date(new Date().setHours(0, 0, 0, 0));
    private threadEl?: ElementRef<HTMLElement>;

    @ViewChild('thread') set threadRef(el: ElementRef<HTMLElement> | undefined) {
        this.threadEl = el;
        this.scrollThreadToEnd();
    }

    mediaUrl = (path: string) => (!path || /^(https?:|blob:)/.test(path) ? path : `${environment.mediaUrl}/${path}`);

    leadFollowUpFile?: FilePreview;
    file?: File;

    scheduleForm!: FormGroup;
    followUpCompleteForm!: FormGroup;

    get leadIdControl(): AbstractControl {
        return this.scheduleForm.get('leadId')!;
    }
    get followUpTypeControl(): AbstractControl {
        return this.scheduleForm.get('followUpType')!;
    }
    get followUpDateControl(): AbstractControl {
        return this.scheduleForm.get('followUpDate')!;
    }
    get remarksControl(): AbstractControl {
        return this.scheduleForm.get('remarks')!;
    }

    /** A lead follow-up of type Visiting needs the products that were visited before it can be finished. */
    get visitNeedsProducts(): boolean {
        return !this.propertyId && Number(this.selectedSchedule?.followUpType) === FollowUpTypeEnum.Visiting;
    }

    /** The scheduled visit did not take place (client postponed): no visited products, the follow-up is still closed. */
    visitPostponed = signal(false);

    setVisitPostponed(value: boolean) {
        this.visitPostponed.set(value);
        if (value) this.followUpCompleteForm.get('visitedProductIds')?.reset();
    }

    ngOnInit() {
        this.scheduleForm = this.fb.group({
            leadId: [this.leadId],
            propertyId: [this.propertyId],
            followUpType: [null, [Validators.required]],
            followUpDate: [this.getDefaultFollowUpDate(), [Validators.required]],
            remarks: [null]
        });

        this.followUpCompleteForm = this.fb.group({
            visitedProductIds: [null],
            followUpFeedback: [null, [Validators.required]]
        });
    }

    private getDefaultFollowUpDate(): Date {
        const date = new Date();
        date.setHours(10, 0, 0, 0);
        return date;
    }

    ngOnChanges(changes: any) {
        const target = changes['leadId'] || changes['propertyId'] || changes['visible'];
        if (target && this.visible && (this.leadId || this.propertyId)) {
            this.loadHistory();
        }
        if (changes['leadId'] && this.scheduleForm) {
            this.scheduleForm.patchValue({ leadId: this.leadId });
        }
        if (changes['propertyId'] && this.scheduleForm) {
            this.scheduleForm.patchValue({ propertyId: this.propertyId });
        }
    }

    private loadHistory() {
        this.now = Date.now();
        this.historyLoading.set(true);
        this.lead.set(null);
        this.leadActivities.set([]);
        this.product.set(null);
        if (this.propertyId) {
            this.productService.getBasicInfoFull(this.propertyId).subscribe({ next: (res) => this.product.set(res?.success ? res.data : null), error: () => this.product.set(null) });
        }
        const request$: Observable<any> = this.propertyId ? this.productService.getFollowUpHistory(this.propertyId) : this.leadService.getDetails(this.leadId!);
        request$.pipe(finalize(() => this.historyLoading.set(false))).subscribe({
            next: (res: any) => {
                const list: any[] = (this.propertyId ? res?.data : (res?.data?.schedules ?? res?.data?.Schedules)) ?? [];
                this.history.set([...list].sort((a, b) => (a.followUpDate ?? 0) - (b.followUpDate ?? 0)));
                if (!this.propertyId) {
                    this.lead.set(res?.data?.lead ?? null);
                    this.leadActivities.set(res?.data?.leadActivities ?? []);
                }
                this.scrollThreadToEnd();
            },
            error: () => this.history.set([])
        });
    }

    private scrollThreadToEnd() {
        setTimeout(() => {
            const el = this.threadEl?.nativeElement;
            if (el) el.scrollTop = el.scrollHeight;
        }, 80);
    }

    requirementAddress(req: any): string {
        const parts = [req?.areaName, req?.cityName, req?.zone].filter((p) => p && String(p).trim().length);
        return parts.length ? parts.join(', ') : '';
    }

    range(min: any, max: any): string {
        if (min && max) return min === max ? `${min}` : `${min} – ${max}`;
        return min || max || '';
    }

    productAddress(p: any): string {
        const parts: string[] = [];
        if (p?.houseNo) parts.push(`House ${p.houseNo}`);
        if (p?.road) parts.push(`Road ${p.road}`);
        if (p?.areaName) parts.push(p.areaName);
        if (p?.cityName) parts.push(p.cityName);
        if (p?.zoneName) parts.push(p.zoneName);
        return parts.join(', ');
    }

    userName(id: number | null | undefined): string {
        if (!id) return '';
        return this.usersStore.users().find((u: any) => u.user?.id === id)?.user?.name ?? '';
    }

    initials(name: string): string {
        const parts = (name || '').trim().split(/\s+/).filter(Boolean);
        return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase() || '?';
    }

    typeLabel(type: number | string): string {
        return this.followUpTypeOptions.find((o) => o.value === String(type))?.label ?? 'Follow-up';
    }

    typeIcon(type: number | string): string {
        switch (String(type)) {
            case '1':
                return 'pi-phone';
            case '2':
                return 'pi-users';
            case '3':
                return 'pi-map-marker';
            case '4':
                return 'pi-image';
            default:
                return 'pi-comment';
        }
    }

    isDone(f: any): boolean {
        return !!(f.isCompleted ?? f.is_completed);
    }

    /** The follow-up that is being marked done right now. */
    isCurrent(f: any): boolean {
        return this.isFollowUpDone && !!this.selectedSchedule?.id && f.id === this.selectedSchedule.id && !this.isDone(f);
    }

    sameDay(a: number, b: number): boolean {
        return new Date(a).toDateString() === new Date(b).toDateString();
    }

    setType(value: string) {
        this.followUpTypeControl.setValue(value);
        this.followUpTypeControl.markAsTouched();
    }

    setPreset(kind: 'tomorrow' | '3d' | 'week') {
        const d = new Date();
        d.setHours(10, 0, 0, 0);
        d.setDate(d.getDate() + (kind === 'tomorrow' ? 1 : kind === '3d' ? 3 : 7));
        this.followUpDateControl.setValue(d);
    }

    hideDialog() {
        this.visible = false;
        this.visibleChange.emit(this.visible);
        this.scheduleForm.reset({
            leadId: this.leadId,
            propertyId: this.propertyId,
            followUpDate: this.getDefaultFollowUpDate()
        });
        this.followUpCompleteForm.reset();
        this.visitPostponed.set(false);
        this.leadFollowUpFile = undefined;
        this.file = undefined;
    }

    /** Follow-ups that are still open, so the user does not double-book. */
    pendingPlans(): any[] {
        return this.history().filter((f) => !this.isDone(f));
    }

    addSchedule() {
        if (this.isLoading()) return;
        if (this.scheduleForm.invalid) {
            this.scheduleForm.markAllAsTouched();
            return;
        }
        this.isLoading.set(true);

        let payload: any;
        let serviceCall: any;

        if (this.propertyId) {
            payload = {
                property_id: this.propertyId,
                follow_up_type: Number(this.followUpTypeControl.value),
                follow_up_date: new Date(this.followUpDateControl.value!).getTime(),
                remarks: this.remarksControl.value
            };
            serviceCall = this.productService.addSchedule(payload);
        } else {
            payload = {
                lead_id: this.leadIdControl.value,
                follow_up_type: Number(this.followUpTypeControl.value),
                follow_up_date: new Date(this.followUpDateControl.value!).getTime(),
                remarks: this.remarksControl.value
            };
            serviceCall = this.leadService.addSchedule(payload);
        }

        serviceCall.subscribe({
            next: (response: ApiResponse<any>) => {
                if (response.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Added',
                        detail: 'Schedule added successfully!'
                    });
                    this.updated.emit();
                    this.hideDialog();
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: response.data?.message || 'Action failed.'
                    });
                }
                this.isLoading.set(false);
            },
            error: (err: any) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong.'
                });
                this.isLoading.set(false);
            }
        });
    }

    completeSchedule() {
        if (this.followUpCompleteForm.invalid || !this.followUpCompleteForm.get('followUpFeedback')?.value?.trim()) {
            this.followUpCompleteForm.markAllAsTouched();
            this.followUpCompleteForm.get('followUpFeedback')?.setErrors({ required: true });
            return;
        }
        // A finished lead visit must say which products the client saw.
        const postponed = this.visitNeedsProducts && this.visitPostponed();
        if (this.visitNeedsProducts && !postponed && !this.followUpCompleteForm.get('visitedProductIds')?.value?.length) {
            this.followUpCompleteForm.get('visitedProductIds')?.markAsTouched();
            this.messageService.add({ severity: 'warn', summary: 'Choose the visited products', detail: 'Pick at least one product the client visited.' });
            return;
        }
        this.isLoading.set(true);

        const formData = new FormData();
        formData.append('id', this.selectedSchedule.id);
        formData.append('completed_note', this.followUpCompleteForm.get('followUpFeedback')?.value);

        if (postponed) {
            formData.append('visit_postponed', 'true');
        } else if (this.followUpCompleteForm.get('visitedProductIds')?.value?.length > 0) {
            this.followUpCompleteForm.get('visitedProductIds')?.value.forEach((id: any) => {
                formData.append('property_ids', id.toString());
            });
        }

        if (this.file) {
            formData.append('file', this.file, this.file.name);
        }

        // Lead follow-ups: the next follow-up is saved in the same call, so a lead can never be left without one
        // (the server requires it from a sales advisor finishing the lead's last open follow-up).
        const isLead = !this.propertyId;
        const hasNext = !!(this.followUpTypeControl.value && this.followUpDateControl.value);
        if (isLead && hasNext) {
            formData.append('next_follow_up_type', String(Number(this.followUpTypeControl.value)));
            formData.append('next_follow_up_date', String(new Date(this.followUpDateControl.value!).getTime()));
            if (this.remarksControl.value) formData.append('next_remarks', this.remarksControl.value);
        }

        let serviceCall: any;
        if (this.propertyId) {
            serviceCall = this.productService.completeSchedule(formData);
        } else {
            serviceCall = this.leadService.completeSchedule(formData);
        }

        serviceCall
            .pipe(
                switchMap((response: any) => {
                    // Do not plan the next follow-up if finishing this one failed.
                    if (response && response.success === false) return of(response);
                    // (a lead's next follow-up already went with the completion above)
                    if (!isLead && hasNext) {
                        let nextPayload: any;
                        if (this.propertyId) {
                            nextPayload = {
                                property_id: this.propertyId,
                                follow_up_type: Number(this.followUpTypeControl.value),
                                follow_up_date: new Date(this.followUpDateControl.value!).getTime(),
                                remarks: this.remarksControl.value
                            };
                            return this.productService.addSchedule(nextPayload);
                        } else if (this.leadId || this.selectedSchedule?.leadId) {
                            nextPayload = {
                                lead_id: this.leadId || this.selectedSchedule.leadId,
                                follow_up_type: Number(this.followUpTypeControl.value),
                                follow_up_date: new Date(this.followUpDateControl.value!).getTime(),
                                remarks: this.remarksControl.value
                            };
                            return this.leadService.addSchedule(nextPayload);
                        }
                    }
                    return of(response);
                }),
                finalize(() => this.isLoading.set(false))
            )
            .subscribe({
                next: (response: ApiResponse<any>) => {
                    // Either call (complete / add next) can answer { success: false, message }.
                    if (response && response.success === false) {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Not saved',
                            detail: response.message || response.data?.message || 'Action failed.'
                        });
                        return;
                    }

                    this.messageService.add({
                        severity: 'success',
                        summary: 'Added',
                        detail: 'Schedule completed successfully!'
                    });

                    this.updated.emit();
                    this.hideDialog();
                },
                error: (err: any) => {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: err?.error?.message || 'Something went wrong.'
                    });
                }
            });
    }

    /** Lead only: complete this follow-up, then move the lead to Junk. The "What happened?" text is the junk reason. */
    markJunk() {
        const feedback = String(this.followUpCompleteForm.get('followUpFeedback')?.value ?? '').trim();
        const leadId = this.leadId || this.selectedSchedule?.leadId;
        if (!feedback || !leadId || !this.selectedSchedule?.id) {
            this.followUpCompleteForm.markAllAsTouched();
            this.followUpCompleteForm.get('followUpFeedback')?.setErrors({ required: true });
            return;
        }
        if (this.isLoading()) return;
        this.isLoading.set(true);

        // Sales advisors cannot junk: the request goes to whoever assigned the lead, who calls the client and decides.
        if (this.isSeller()) {
            this.leadService
                .requestJunk({ lead_id: Number(leadId), reason: feedback, follow_up_id: Number(this.selectedSchedule.id), completed_note: feedback })
                .pipe(finalize(() => this.isLoading.set(false)))
                .subscribe({
                    next: (res) => {
                        if (res?.success === false) {
                            this.messageService.add({ severity: 'error', summary: 'Not sent', detail: res.message || 'The junk request could not be sent.' });
                            return;
                        }
                        this.messageService.add({
                            severity: 'success',
                            summary: 'Junk request sent',
                            detail: 'The call center will call the client, then junk or reassign the lead. Until then it is view-only for you.' + (this.file ? ' The photo was not kept.' : '')
                        });
                        this.updated.emit();
                        this.hideDialog();
                    },
                    error: (err: any) => this.messageService.add({ severity: 'error', summary: 'Not sent', detail: err?.error?.message || 'Something went wrong.' })
                });
            return;
        }

        const formData = new FormData();
        formData.append('id', this.selectedSchedule.id);
        formData.append('completed_note', feedback);
        formData.append('closing_as_junk', 'true');
        if (this.file) formData.append('file', this.file, this.file.name);

        this.leadService
            .completeSchedule(formData)
            .pipe(
                switchMap((res: any) => (res?.success === false ? of(res) : this.leadService.onProgress({ lead_id: Number(leadId), status: LeadActivityStatus.Junk, remarks: feedback }))),
                finalize(() => this.isLoading.set(false))
            )
            .subscribe({
                next: (res: any) => {
                    if (res?.success === false) {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: res?.data?.message || res?.message || 'Action failed.' });
                        return;
                    }
                    this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Follow-up completed and lead moved to Junk' });
                    this.updated.emit();
                    this.hideDialog();
                },
                error: (err: any) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'Something went wrong.' })
            });
    }

    isInvalid(controlName: string) {
        const control = this.scheduleForm.get(controlName) ?? this.followUpCompleteForm.get(controlName);
        return control?.invalid && control.touched;
    }

    isImage(file: any): boolean {
        if (!file) return false;
        if (typeof file === 'string' && file.startsWith('blob:')) return true;
        if (typeof file === 'string') {
            const clean = file.split('?')[0];
            return /\.(jpg|jpeg|png|gif)$/i.test(clean);
        }
        return file.type?.startsWith('image/');
    }

    removeImage() {
        this.leadFollowUpFile = undefined;
        this.file = undefined;
    }

    onUploadAuto(event: FileUploadHandlerEvent) {
        this.leadFollowUpFile = {
            url: URL.createObjectURL(event.files[0]),
            type: event.files[0].type
        };
        this.file = event.files[0];
        this.isUploading.set(false);
    }

    onBeforeUpload() {
        this.isUploading.set(true);
    }

    onError(event: any) {
        this.isUploading.set(false);
    }
}
