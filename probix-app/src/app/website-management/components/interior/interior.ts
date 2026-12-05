import { Component, inject, OnInit, ViewChild } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { ImageUpload } from '@/shared/components/image-upload/image-upload';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { Table, TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { ToolbarModule } from 'primeng/toolbar';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { InteriorService } from '../../services/interior.service';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { Interior as IInterior, InteriorRequest } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';

@Component({
    selector: 'app-interior',
    imports: [PageGuideComponent, ImageUpload, CommonModule, ReactiveFormsModule, TableModule, ButtonModule, ToolbarModule, DialogModule, InputTextModule, TextareaModule, ToggleSwitchModule, ToastModule, ConfirmDialogModule, IconFieldModule, InputIconModule, TagModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './interior.html'
})
export class Interior implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    mediaUrl = environment.mediaUrl;

    @ViewChild('dt') dt!: Table;

    items: IInterior[] = [];
    loading = false;
    uploading = false;

    itemDialog = false;
    itemForm!: FormGroup;
    isEditMode = false;
    currentEditId?: number;

    constructor(
        private service: InteriorService,
        private uploadService: WebsiteUploadService,
        private fb: FormBuilder,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {
        this.createForm();
    }

    ngOnInit(): void {
        this.loadItems();
    }

    createForm() {
        this.itemForm = this.fb.group({
            title_en: ['', [Validators.required, Validators.maxLength(500)]],
            title_bn: ['', [Validators.maxLength(500)]],
            subtitle_en: [''],
            subtitle_bn: [''],
            banner_image: [''],
            status: [true]
        });
    }

    loadItems() {
        this.loading = true;
        this.service.getAll().subscribe({
            next: (res) => {
                this.items = res.success && res.data ? res.data : [];
                this.loading = false;
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load Interiors' });
                this.loading = false;
            }
        });
    }

    onGlobalFilter(table: Table, event: Event) {
        table.filterGlobal((event.target as HTMLInputElement).value, 'contains');
    }

    onFileSelect(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;
        this.uploading = true;
        this.uploadService.upload(file).subscribe({
            next: (res) => {
                this.uploading = false;
                if (res.success && res.data) this.itemForm.patchValue({ banner_image: res.data.url });
            },
            error: () => (this.uploading = false)
        });
    }

    imageUrl(path?: string | null): string {
        return path ? `${this.mediaUrl}/${path}` : '';
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.itemForm.reset({ status: true });
        this.itemDialog = true;
    }

    editItem(item: IInterior) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.itemForm.patchValue({
            title_en: item.title_en,
            title_bn: item.title_bn ?? '',
            subtitle_en: item.subtitle_en ?? '',
            subtitle_bn: item.subtitle_bn ?? '',
            banner_image: item.banner_image ?? '',
            status: item.status
        });
        this.itemDialog = true;
    }

    deleteItem(item: IInterior) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete <strong>${item.title_en}</strong>?`,
            header: 'Delete Interior',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Interior removed.', life: 3000 });
                            this.loadItems();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete interior', life: 3000 })
                });
            }
        });
    }

    hideDialog() {
        this.itemDialog = false;
    }

    saveItem() {
        if (this.itemForm.invalid) {
            this.itemForm.markAllAsTouched();
            return;
        }

        const payload: InteriorRequest = { ...this.itemForm.value };

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.service.update(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Interior updated successfully.', life: 3000 });
                        this.loadItems();
                        this.hideDialog();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed. Please try again.', life: 3000 });
                    }
                },
                error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed', life: 3000 })
            });
        } else {
            this.service.add(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Interior created successfully.', life: 3000 });
                        this.loadItems();
                        this.hideDialog();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Creation failed. Please try again.', life: 3000 });
                    }
                },
                error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Creation failed', life: 3000 })
            });
        }
    }
}
