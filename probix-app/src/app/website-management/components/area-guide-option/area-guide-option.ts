import { Component, inject, OnInit, ViewChild } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { Table, TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { ToolbarModule } from 'primeng/toolbar';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { AreaGuideListService, AreaGuideOptionService } from '../../services/area-guide.service';
import { AreaGuideList, AreaGuideOption as IAreaGuideOption, AreaGuideOptionRequest } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-area-guide-option',
    imports: [PageGuideComponent, CommonModule, ReactiveFormsModule, TableModule, ButtonModule, ToolbarModule, DialogModule, InputTextModule, ToggleSwitchModule, SelectModule, ToastModule, ConfirmDialogModule, IconFieldModule, InputIconModule, TagModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './area-guide-option.html'
})
export class AreaGuideOption implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    @ViewChild('dt') dt!: Table;

    items: IAreaGuideOption[] = [];
    areaLists: AreaGuideList[] = [];
    loading = false;

    itemDialog = false;
    itemForm!: FormGroup;
    isEditMode = false;
    currentEditId?: number;

    constructor(
        private service: AreaGuideOptionService,
        private areaListService: AreaGuideListService,
        private fb: FormBuilder,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {
        this.createForm();
    }

    ngOnInit(): void {
        this.loadAreaLists();
        this.loadItems();
    }

    createForm() {
        this.itemForm = this.fb.group({
            title_en: ['', [Validators.required, Validators.maxLength(255)]],
            title_bn: ['', [Validators.maxLength(255)]],
            area_list_id: [null, Validators.required],
            status: [true]
        });
    }

    loadAreaLists() {
        this.areaListService.getAll().subscribe({
            next: (res) => (this.areaLists = res.success && res.data ? res.data : [])
        });
    }

    areaListName(id: number): string {
        return this.areaLists.find((a) => a.id === id)?.title_en ?? '';
    }

    loadItems() {
        this.loading = true;
        this.service.getAll().subscribe({
            next: (res) => {
                this.items = res.success && res.data ? res.data : [];
                this.loading = false;
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load Area Options' });
                this.loading = false;
            }
        });
    }

    onGlobalFilter(table: Table, event: Event) {
        table.filterGlobal((event.target as HTMLInputElement).value, 'contains');
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.itemForm.reset({ status: true });
        this.itemDialog = true;
    }

    editItem(item: IAreaGuideOption) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.itemForm.patchValue({
            title_en: item.title_en,
            title_bn: item.title_bn ?? '',
            area_list_id: item.area_list_id,
            status: item.status
        });
        this.itemDialog = true;
    }

    deleteItem(item: IAreaGuideOption) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete <strong>${item.title_en}</strong>?`,
            header: 'Delete Option',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Option removed.', life: 3000 });
                            this.loadItems();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete option', life: 3000 })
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

        const payload: AreaGuideOptionRequest = { ...this.itemForm.value };

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.service.update(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Option updated successfully.', life: 3000 });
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
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Option created successfully.', life: 3000 });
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
