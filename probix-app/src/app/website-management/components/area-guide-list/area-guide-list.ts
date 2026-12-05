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
import { AreaGuideListService } from '../../services/area-guide.service';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { AreaGuideList as IAreaGuideList, AreaGuideListRequest } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';

@Component({
    selector: 'app-area-guide-list',
    imports: [PageGuideComponent, ImageUpload, CommonModule, ReactiveFormsModule, TableModule, ButtonModule, ToolbarModule, DialogModule, InputTextModule, TextareaModule, ToggleSwitchModule, ToastModule, ConfirmDialogModule, IconFieldModule, InputIconModule, TagModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './area-guide-list.html'
})
export class AreaGuideList implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    mediaUrl = environment.mediaUrl;

    @ViewChild('dt') dt!: Table;

    items: IAreaGuideList[] = [];
    loading = false;
    uploadingThumbnail = false;
    uploadingBanner = false;

    itemDialog = false;
    itemForm!: FormGroup;
    isEditMode = false;
    currentEditId?: number;

    constructor(
        private service: AreaGuideListService,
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
            title_en: ['', [Validators.required, Validators.maxLength(255)]],
            title_bn: ['', [Validators.maxLength(255)]],
            thumbnail: [''],
            banner: [''],
            meta_description: ['', [Validators.maxLength(1000)]],
            tagline_en: ['', [Validators.maxLength(400)]],
            tagline_bn: ['', [Validators.maxLength(400)]],
            listing_area_id: [null],
            serial_no: [1],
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
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load Area List' });
                this.loading = false;
            }
        });
    }

    onGlobalFilter(table: Table, event: Event) {
        table.filterGlobal((event.target as HTMLInputElement).value, 'contains');
    }

    onThumbnailSelect(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;
        this.uploadingThumbnail = true;
        this.uploadService.upload(file).subscribe({
            next: (res) => {
                this.uploadingThumbnail = false;
                if (res.success && res.data) this.itemForm.patchValue({ thumbnail: res.data.url });
            },
            error: () => (this.uploadingThumbnail = false)
        });
    }

    onBannerSelect(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;
        this.uploadingBanner = true;
        this.uploadService.upload(file).subscribe({
            next: (res) => {
                this.uploadingBanner = false;
                if (res.success && res.data) this.itemForm.patchValue({ banner: res.data.url });
            },
            error: () => (this.uploadingBanner = false)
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

    editItem(item: IAreaGuideList) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.itemForm.patchValue({
            title_en: item.title_en,
            title_bn: item.title_bn ?? '',
            thumbnail: item.thumbnail ?? '',
            banner: item.banner ?? '',
            meta_description: item.meta_description ?? '',
            tagline_en: item.tagline_en ?? '',
            tagline_bn: item.tagline_bn ?? '',
            listing_area_id: item.listing_area_id ?? null,
            serial_no: item.serial_no ?? 1,
            status: item.status
        });
        this.itemDialog = true;
    }

    deleteItem(item: IAreaGuideList) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete <strong>${item.title_en}</strong>?`,
            header: 'Delete Area',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Area removed.', life: 3000 });
                            this.loadItems();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete area', life: 3000 })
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

        const payload: AreaGuideListRequest = { ...this.itemForm.value };

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.service.update(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Area updated successfully.', life: 3000 });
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
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Area created successfully.', life: 3000 });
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
