import { Component, inject, OnInit, ViewChild } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { ImageUpload } from '@/shared/components/image-upload/image-upload';
import { RichText } from '@/shared/components/rich-text/rich-text';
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
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { AreaGuideListService, AreaGuideOptionService, AreaGuideDetailService } from '../../services/area-guide.service';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { AreaGuideList, AreaGuideOption, AreaGuideDetail as IAreaGuideDetail, AreaGuideDetailRequest } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';

@Component({
    selector: 'app-area-guide-detail',
    imports: [
        PageGuideComponent,
        ImageUpload,
        CommonModule,
        RichText,
        ReactiveFormsModule,
        TableModule,
        ButtonModule,
        ToolbarModule,
        DialogModule,
        InputTextModule,
        TextareaModule,
        ToggleSwitchModule,
        SelectModule,
        ToastModule,
        ConfirmDialogModule,
        IconFieldModule,
        InputIconModule,
        TagModule
    ],
    providers: [MessageService, ConfirmationService],
    templateUrl: './area-guide-detail.html'
})
export class AreaGuideDetail implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    mediaUrl = environment.mediaUrl;

    @ViewChild('dt') dt!: Table;

    items: IAreaGuideDetail[] = [];
    areaLists: AreaGuideList[] = [];
    allOptions: AreaGuideOption[] = [];
    dialogOptions: AreaGuideOption[] = [];
    loading = false;
    uploading = false;

    itemDialog = false;
    itemForm!: FormGroup;
    isEditMode = false;
    currentEditId?: number;

    constructor(
        private service: AreaGuideDetailService,
        private areaListService: AreaGuideListService,
        private optionService: AreaGuideOptionService,
        private uploadService: WebsiteUploadService,
        private fb: FormBuilder,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {
        this.createForm();
    }

    ngOnInit(): void {
        this.areaListService.getAll().subscribe({ next: (res) => (this.areaLists = res.success && res.data ? res.data : []) });
        this.optionService.getAll().subscribe({ next: (res) => (this.allOptions = res.success && res.data ? res.data : []) });
        this.loadItems();

        this.itemForm.get('area_id')!.valueChanges.subscribe((areaId) => {
            this.dialogOptions = this.allOptions.filter((o) => o.area_list_id === areaId);
            this.itemForm.patchValue({ option_id: null }, { emitEvent: false });
        });
    }

    createForm() {
        this.itemForm = this.fb.group({
            area_id: [null, Validators.required],
            option_id: [null, Validators.required],
            description_en: [''],
            description_bn: [''],
            image: [''],
            first_video_url: [''],
            second_video_url: [''],
            meta_description: [''],
            status: [true]
        });
    }

    areaListName(id: number): string {
        return this.areaLists.find((a) => a.id === id)?.title_en ?? '';
    }

    optionName(id: number): string {
        return this.allOptions.find((o) => o.id === id)?.title_en ?? '';
    }

    loadItems() {
        this.loading = true;
        this.service.getAll().subscribe({
            next: (res) => {
                this.items = res.success && res.data ? res.data : [];
                this.loading = false;
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load Area Details' });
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
                if (res.success && res.data) this.itemForm.patchValue({ image: res.data.url });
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
        this.dialogOptions = [];
        this.itemForm.reset({ status: true });
        this.itemDialog = true;
    }

    editItem(item: IAreaGuideDetail) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.dialogOptions = this.allOptions.filter((o) => o.area_list_id === item.area_id);
        this.itemForm.patchValue({
            area_id: item.area_id,
            option_id: item.option_id,
            description_en: item.description_en ?? '',
            description_bn: item.description_bn ?? '',
            image: item.image ?? '',
            first_video_url: item.first_video_url ?? '',
            second_video_url: item.second_video_url ?? '',
            meta_description: item.meta_description ?? '',
            status: item.status
        });
        this.itemDialog = true;
    }

    deleteItem(item: IAreaGuideDetail) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete this area detail entry?`,
            header: 'Delete Area Detail',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Entry removed.', life: 3000 });
                            this.loadItems();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete entry', life: 3000 })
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

        const payload: AreaGuideDetailRequest = { ...this.itemForm.value };

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.service.update(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Entry updated successfully.', life: 3000 });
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
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Entry created successfully.', life: 3000 });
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
