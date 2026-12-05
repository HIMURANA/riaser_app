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
import { InputNumberModule } from 'primeng/inputnumber';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { InteriorService, InteriorGalleryService } from '../../services/interior.service';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { Interior, InteriorGallery as IInteriorGallery, InteriorGalleryRequest } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';

@Component({
    selector: 'app-interior-gallery',
    imports: [
        PageGuideComponent,
        ImageUpload,
        CommonModule,
        ReactiveFormsModule,
        TableModule,
        ButtonModule,
        ToolbarModule,
        DialogModule,
        InputTextModule,
        InputNumberModule,
        ToggleSwitchModule,
        SelectModule,
        ToastModule,
        ConfirmDialogModule,
        IconFieldModule,
        InputIconModule,
        TagModule
    ],
    providers: [MessageService, ConfirmationService],
    templateUrl: './interior-gallery.html'
})
export class InteriorGallery implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    mediaUrl = environment.mediaUrl;

    @ViewChild('dt') dt!: Table;

    items: IInteriorGallery[] = [];
    interiors: Interior[] = [];
    loading = false;
    uploading = false;

    itemDialog = false;
    itemForm!: FormGroup;
    isEditMode = false;
    currentEditId?: number;

    constructor(
        private service: InteriorGalleryService,
        private interiorService: InteriorService,
        private uploadService: WebsiteUploadService,
        private fb: FormBuilder,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {
        this.createForm();
    }

    ngOnInit(): void {
        this.interiorService.getAll().subscribe({ next: (res) => (this.interiors = res.success && res.data ? res.data : []) });
        this.loadItems();
    }

    createForm() {
        this.itemForm = this.fb.group({
            interior_id: [null, Validators.required],
            title_en: ['', [Validators.required, Validators.maxLength(255)]],
            title_bn: ['', [Validators.maxLength(255)]],
            image_url: [''],
            serial_no: [1],
            status: [true]
        });
    }

    interiorName(id: number): string {
        return this.interiors.find((i) => i.id === id)?.title_en ?? '';
    }

    loadItems() {
        this.loading = true;
        this.service.getAll().subscribe({
            next: (res) => {
                this.items = res.success && res.data ? res.data : [];
                this.loading = false;
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load Interior Gallery' });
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
                if (res.success && res.data) this.itemForm.patchValue({ image_url: res.data.url });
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
        this.itemForm.reset({ serial_no: 1, status: true });
        this.itemDialog = true;
    }

    editItem(item: IInteriorGallery) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.itemForm.patchValue({
            interior_id: item.interior_id,
            title_en: item.title_en,
            title_bn: item.title_bn ?? '',
            image_url: item.image_url ?? '',
            serial_no: item.serial_no ?? 1,
            status: item.status
        });
        this.itemDialog = true;
    }

    deleteItem(item: IInteriorGallery) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete this image?`,
            header: 'Delete Image',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Image removed.', life: 3000 });
                            this.loadItems();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete image', life: 3000 })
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

        const payload: InteriorGalleryRequest = { ...this.itemForm.value };

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.service.update(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Image updated successfully.', life: 3000 });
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
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Image added successfully.', life: 3000 });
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
