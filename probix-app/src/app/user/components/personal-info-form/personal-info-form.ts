import { Component, inject, Input, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { CheckboxModule } from 'primeng/checkbox';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { PersonalInfoService } from '../../services/personal-info.service';
import { PersonalInfo, GENDER_OPTIONS, RELIGION_OPTIONS, MARITAL_STATUS_OPTIONS, BLOOD_GROUP_OPTIONS } from '../../models/personal-info.model';
import { environment } from '@/environments/environment';
import { AttachmentPreview, AttachmentPreviewTarget } from '@/shared/components/attachment-preview/attachment-preview';

@Component({
    selector: 'app-personal-info-form',
    standalone: true,
    imports: [CommonModule, FormsModule, ReactiveFormsModule, CardModule, ButtonModule, InputTextModule, TextareaModule, SelectModule, DatePickerModule, CheckboxModule, ToastModule, AttachmentPreview],
    providers: [MessageService],
    templateUrl: './personal-info-form.html'
})
export class PersonalInfoForm implements OnChanges {
    @Input() userId!: number;
    @Input() canEdit = true;

    private fb = inject(FormBuilder);
    private personalInfoService = inject(PersonalInfoService);
    private messageService = inject(MessageService);

    mediaUrl = environment.mediaUrl;

    genderOptions = GENDER_OPTIONS;
    religionOptions = RELIGION_OPTIONS;
    maritalStatusOptions = MARITAL_STATUS_OPTIONS;
    bloodGroupOptions = BLOOD_GROUP_OPTIONS;

    isLoading = false;
    isSaving = false;
    uploadingField: string | null = null;
    sameAsPresentAddress = false;
    previewTarget: AttachmentPreviewTarget | null = null;

    // Kept as fields rather than inline template string literals to sidestep apostrophe-quoting in HTML attributes.
    readonly fatherNidLabel = "Father's NID Attachment";
    readonly motherNidLabel = "Mother's NID Attachment";

    form: FormGroup = this.fb.group({
        first_name: ['', Validators.required],
        last_name: [''],
        dob: [null as Date | null],
        gender: [null],
        religion: [null],
        marital_status: [null],
        blood_group: [null],
        national_id: [''],
        nid_attachment: [''],
        primary_mobile: [''],
        secondary_mobile: [''],
        emergency_contact: [''],
        father_name: [''],
        father_phone: [''],
        father_nid: [''],
        father_nid_attachment: [''],
        mother_name: [''],
        mother_phone: [''],
        mother_nid: [''],
        mother_nid_attachment: [''],
        local_guardian_name: [''],
        local_guardian_phone: [''],
        present_address: [''],
        permanent_address: [''],
        cv_attachment: ['']
    });

    ngOnChanges(changes: SimpleChanges) {
        if (changes['userId'] && this.userId) {
            this.load();
        }
        if (!this.canEdit) {
            this.form.disable();
        }
    }

    load() {
        this.isLoading = true;
        this.personalInfoService.get(this.userId).subscribe({
            next: (res) => {
                this.isLoading = false;
                if (res.success && res.data) {
                    const data = res.data;
                    this.form.patchValue({
                        ...data,
                        dob: data.dob ? new Date(data.dob) : null
                    });
                    this.sameAsPresentAddress = !!data.present_address && data.present_address === data.permanent_address;
                }
                if (!this.canEdit) this.form.disable();
            },
            error: () => {
                this.isLoading = false;
            }
        });
    }

    onSameAsPresentChange(checked: boolean) {
        this.sameAsPresentAddress = checked;
        if (checked) {
            this.form.patchValue({ permanent_address: this.form.value.present_address });
        }
    }

    onPresentAddressInput() {
        if (this.sameAsPresentAddress) {
            this.form.patchValue({ permanent_address: this.form.value.present_address });
        }
    }

    onFileSelected(event: Event, controlName: string) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;

        this.uploadingField = controlName;
        this.personalInfoService.uploadAttachment(file).subscribe({
            next: (res) => {
                this.uploadingField = null;
                if (res.success) {
                    this.form.patchValue({ [controlName]: res.data.url });
                    this.messageService.add({ severity: 'success', summary: 'Uploaded', detail: 'File uploaded successfully' });
                }
            },
            error: (err) => {
                this.uploadingField = null;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Upload failed' });
            }
        });
        input.value = '';
    }

    onCvSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;

        if (file.type !== 'application/pdf' && !file.name.toLowerCase().endsWith('.pdf')) {
            this.messageService.add({ severity: 'error', summary: 'Invalid file', detail: 'CV must be a PDF file' });
            input.value = '';
            return;
        }

        this.uploadingField = 'cv_attachment';
        this.personalInfoService.uploadCv(file).subscribe({
            next: (res) => {
                this.uploadingField = null;
                if (res.success) {
                    this.form.patchValue({ cv_attachment: res.data.url });
                    this.messageService.add({ severity: 'success', summary: 'Uploaded', detail: 'CV uploaded successfully' });
                }
            },
            error: (err) => {
                this.uploadingField = null;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'CV upload failed' });
            }
        });
        input.value = '';
    }

    attachmentUrl(filename: string | null): string {
        return filename ? `${this.mediaUrl}/${filename}` : '';
    }

    preview(filename: string | null, label: string) {
        if (!filename) return;
        this.previewTarget = { url: this.attachmentUrl(filename), name: label };
    }

    save() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        this.isSaving = true;
        const value = this.form.getRawValue();
        const payload: Partial<PersonalInfo> = {
            ...value,
            dob: value.dob ? new Date(value.dob).getTime() : null
        };

        this.personalInfoService.save(this.userId, payload).subscribe({
            next: (res) => {
                this.isSaving = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Personal info updated successfully' });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: (res as any).message || 'Save failed' });
                }
            },
            error: (err) => {
                this.isSaving = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' });
            }
        });
    }
}
