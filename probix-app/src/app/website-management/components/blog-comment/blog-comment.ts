import { Component, inject, OnInit, ViewChild } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { Table, TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { BlogCommentService } from '../../services/blog-comment.service';
import { BlogComment as IBlogComment } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-blog-comment',
    imports: [PageGuideComponent, CommonModule, FormsModule, TableModule, ButtonModule, ToggleSwitchModule, ToastModule, ConfirmDialogModule, IconFieldModule, InputIconModule, InputTextModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './blog-comment.html'
})
export class BlogComment implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    @ViewChild('dt') dt!: Table;

    items: IBlogComment[] = [];
    loading = false;

    constructor(
        private service: BlogCommentService,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {}

    ngOnInit(): void {
        this.loadItems();
    }

    loadItems() {
        this.loading = true;
        this.service.getAll().subscribe({
            next: (res) => {
                this.items = res.success && res.data ? res.data : [];
                this.loading = false;
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load comments' });
                this.loading = false;
            }
        });
    }

    onGlobalFilter(table: Table, event: Event) {
        table.filterGlobal((event.target as HTMLInputElement).value, 'contains');
    }

    toggleStatus(item: IBlogComment) {
        const newStatus = !item.status;
        this.service.updateStatus({ id: item.id, status: newStatus }).subscribe({
            next: (res) => {
                if (res.success) {
                    item.status = newStatus;
                    this.messageService.add({ severity: 'success', summary: 'Updated', detail: newStatus ? 'Comment shown on site.' : 'Comment hidden from site.', life: 3000 });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Update failed', life: 3000 });
                }
            },
            error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed', life: 3000 })
        });
    }

    deleteItem(item: IBlogComment) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete the comment from <strong>${item.name}</strong>?`,
            header: 'Delete Comment',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Comment removed.', life: 3000 });
                            this.loadItems();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete comment', life: 3000 })
                });
            }
        });
    }
}
