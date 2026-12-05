import { Component, inject, Input, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { ApiResponse } from '@/store/master/master.interface';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { MessageService, ConfirmationService } from 'primeng/api';
import { EducationService } from '../../services/education.service';
import { Education, EducationLevel, EDUCATION_LEVEL_OPTIONS, EDUCATION_BOARD_OPTIONS, BOARD_APPLICABLE_LEVELS } from '../../models/education.model';
import { environment } from '@/environments/environment';
import { AttachmentPreview, AttachmentPreviewTarget } from '@/shared/components/attachment-preview/attachment-preview';

@Component({
    selector: 'app-education-list',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, TableModule, ButtonModule, DialogModule, InputTextModule, InputNumberModule, TextareaModule, SelectModule, ToastModule, ConfirmDialogModule, AttachmentPreview],
    providers: [MessageService, ConfirmationService],
    templateUrl: './education-list.html'
})
export class EducationList implements OnChanges {
    @Input() userId!: number;
    @Input() canEdit = true;

    private fb = inject(FormBuilder);
    private educationService = inject(EducationService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    mediaUrl = environment.mediaUrl;
    levelOptions = EDUCATION_LEVEL_OPTIONS;
    boardOptions = EDUCATION_BOARD_OPTIONS;

    items: Education[] = [];
    loading = false;
    uploadingField: string | null = null;

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;
    previewTarget: AttachmentPreviewTarget | null = null;

    form: FormGroup = this.fb.group({
        level: [null, Validators.required],
        board: [null],
        major_or_group: [''],
        institute_name: ['', Validators.required],
        year_of_passing: [null],
        result: [''],
        certificate_attachment: [''],
        additional_achievement: [''],
        additional_achievement_attachment: ['']
    });

    get isBoardApplicable(): boolean {
        return BOARD_APPLICABLE_LEVELS.includes(this.form.value.level as EducationLevel);
    }

    constructor() {
        this.form.get('level')!.valueChanges.subscribe(() => {
            if (!this.isBoardApplicable) {
                this.form.get('board')!.setValue(null);
            }
        });
    }

    ngOnChanges(changes: SimpleChanges) {
        if (changes['userId'] && this.userId) {
            this.load();
        }
    }

    load() {
        this.loading = true;
        this.educationService.getByUser(this.userId).subscribe({
            next: (res) => {
                this.loading = false;
                if (res.success) this.items = res.data || [];
            },
            error: () => {
                this.loading = false;
            }
        });
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.form.reset();
        this.itemDialog = true;
    }

    editItem(item: Education) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset(item);
        this.itemDialog = true;
    }

    hideDialog() {
        this.itemDialog = false;
        this.form.reset();
    }

    onFileSelected(event: Event, controlName: string) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;

        this.uploadingField = controlName;
        this.educationService.uploadAttachment(file).subscribe({
            next: (res) => {
                this.uploadingField = null;
                if (res.success) {
                    this.form.patchValue({ [controlName]: res.data.url });
                }
            },
            error: (err) => {
                this.uploadingField = null;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Upload failed' });
            }
        });
        input.value = '';
    }

    attachmentUrl(filename?: string | null): string {
        return filename ? `${this.mediaUrl}/${filename}` : '';
    }

    preview(filename: string | null | undefined, label: string) {
        if (!filename) return;
        this.previewTarget = { url: this.attachmentUrl(filename), name: label };
    }

    saveItem() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        const value = this.form.value;
        const request$: Observable<ApiResponse<any>> = this.isEditMode && this.currentEditId ? this.educationService.update({ ...value, id: this.currentEditId }) : this.educationService.add({ ...value, user_id: this.userId });

        request$.subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Education record ${this.isEditMode ? 'updated' : 'added'} successfully` });
                    this.hideDialog();
                    this.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: (res as any).message || 'Save failed' });
                }
            },
            error: (err) => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' });
            }
        });
    }

    deleteItem(item: Education) {
        this.confirmationService.confirm({
            message: `Delete this education record (${item.institute_name || ''})?`,
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.educationService.delete(item.id!).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Education record deleted' });
                            this.load();
                        }
                    },
                    error: (err) => {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Delete failed' });
                    }
                });
            }
        });
    }

    levelLabel(level: EducationLevel): string {
        return this.levelOptions.find((o) => o.value === level)?.label || level;
    }

    boardLabel(board?: string | null): string {
        return this.boardOptions.find((o) => o.value === board)?.label || '';
    }
}
