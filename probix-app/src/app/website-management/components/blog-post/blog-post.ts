import { Component, inject, OnInit, ViewChild } from '@angular/core';
import { RichText } from '@/shared/components/rich-text/rich-text';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { ImageUpload } from '@/shared/components/image-upload/image-upload';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { Table, TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { ToolbarModule } from 'primeng/toolbar';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { EditorModule } from 'primeng/editor';
import { SelectModule } from 'primeng/select';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { BlogPostService } from '../../services/blog-post.service';
import { BlogCategoryService } from '../../services/blog-category.service';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { BlogPost as IBlogPost, BlogPostRequest, BlogCategory } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';

@Component({
    selector: 'app-blog-post',
    imports: [
        RichText,
        PageGuideComponent,
        ImageUpload,
        CommonModule,
        ReactiveFormsModule,
        TableModule,
        ButtonModule,
        ToolbarModule,
        DialogModule,
        InputTextModule,
        TextareaModule,
        EditorModule,
        SelectModule,
        ToggleSwitchModule,
        ToastModule,
        ConfirmDialogModule,
        IconFieldModule,
        InputIconModule,
        TagModule
    ],
    providers: [MessageService, ConfirmationService],
    templateUrl: './blog-post.html'
})
export class BlogPost implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    mediaUrl = environment.mediaUrl;

    @ViewChild('dt') dt!: Table;

    items: IBlogPost[] = [];
    categories: BlogCategory[] = [];
    loading = false;
    uploading = false;

    itemDialog = false;
    itemForm!: FormGroup;
    isEditMode = false;
    currentEditId?: number;

    constructor(
        private service: BlogPostService,
        private categoryService: BlogCategoryService,
        private uploadService: WebsiteUploadService,
        private fb: FormBuilder,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {
        this.createForm();
    }

    ngOnInit(): void {
        this.categoryService.getAll().subscribe({ next: (res) => (this.categories = res.success && res.data ? res.data : []) });
        this.loadItems();
    }

    createForm() {
        this.itemForm = this.fb.group({
            title_en: ['', [Validators.required, Validators.maxLength(500)]],
            title_bn: ['', [Validators.maxLength(500)]],
            content_en: [''],
            content_bn: [''],
            category_id: [null, Validators.required],
            author_name: ['', [Validators.maxLength(255)]],
            image_url: [''],
            meta_description: ['', [Validators.maxLength(1000)]],
            excerpt_en: ['', [Validators.maxLength(500)]],
            excerpt_bn: ['', [Validators.maxLength(500)]],
            tags: ['', [Validators.maxLength(300)]],
            featured: [false],
            reading_minutes: [null],
            published_local: [''],
            seo_title: ['', [Validators.maxLength(200)]],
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
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load Blog Posts' });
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
                if (res.success && res.data) {
                    this.itemForm.patchValue({ image_url: res.data.url });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Image upload failed' });
                }
            },
            error: () => {
                this.uploading = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Image upload failed' });
            }
        });
    }

    imageUrl(path?: string | null): string {
        return path ? `${this.mediaUrl}/${path}` : '';
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        // Every field gets its default: reset() alone leaves them null, and a null "featured" (a bool on the API) makes
        // the create request fail with 400.
        this.itemForm.reset({
            title_en: '',
            title_bn: '',
            content_en: '',
            content_bn: '',
            category_id: null,
            author_name: '',
            image_url: '',
            meta_description: '',
            excerpt_en: '',
            excerpt_bn: '',
            tags: '',
            featured: false,
            reading_minutes: null,
            published_local: '',
            seo_title: '',
            status: true
        });
        this.itemDialog = true;
    }

    /** unix ms -> value for <input type="datetime-local"> (local time) */
    toLocalInput(ms?: number | null): string {
        if (!ms) return '';
        const d = new Date(ms);
        const p = (n: number) => String(n).padStart(2, '0');
        return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}`;
    }

    isScheduled(item: IBlogPost): boolean {
        return !!item.published_at && item.published_at > Date.now();
    }

    editItem(item: IBlogPost) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.itemForm.patchValue({
            title_en: item.title_en,
            title_bn: item.title_bn ?? '',
            content_en: item.content_en ?? '',
            content_bn: item.content_bn ?? '',
            category_id: item.category_id,
            author_name: item.author_name ?? '',
            image_url: item.image_url ?? '',
            meta_description: item.meta_description ?? '',
            excerpt_en: item.excerpt_en ?? '',
            excerpt_bn: item.excerpt_bn ?? '',
            tags: item.tags ?? '',
            featured: item.featured ?? false,
            reading_minutes: item.reading_minutes ?? null,
            published_local: this.toLocalInput(item.published_at),
            seo_title: item.seo_title ?? '',
            status: item.status
        });
        this.itemDialog = true;
    }

    deleteItem(item: IBlogPost) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete <strong>${item.title_en}</strong>?`,
            header: 'Delete Blog Post',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Blog post removed.', life: 3000 });
                            this.loadItems();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete blog post', life: 3000 })
                });
            }
        });
    }

    hideDialog() {
        this.itemDialog = false;
    }

    /** The server's reason: our { message } or ASP.NET's validation { errors: { field: [..] } }. */
    private errorText(err: HttpErrorResponse, fallback: string): string {
        const body = err?.error as { message?: string; errors?: Record<string, string[]> } | null;
        if (body?.message) return body.message;
        const first = body?.errors ? Object.values(body.errors).flat()[0] : undefined;
        return first ?? fallback;
    }

    saveItem() {
        if (this.itemForm.invalid) {
            this.itemForm.markAllAsTouched();
            return;
        }

        const { published_local, ...rest } = this.itemForm.value;
        const payload: BlogPostRequest = {
            ...rest,
            featured: !!rest.featured,
            status: rest.status !== false,
            published_at: published_local ? new Date(published_local).getTime() : null
        };

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.service.update(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Blog post updated successfully.', life: 3000 });
                        this.loadItems();
                        this.hideDialog();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Update failed. Please try again.', life: 3000 });
                    }
                },
                error: (err: HttpErrorResponse) => this.messageService.add({ severity: 'error', summary: 'Error', detail: this.errorText(err, 'Update failed'), life: 5000 })
            });
        } else {
            this.service.add(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Blog post created successfully.', life: 3000 });
                        this.loadItems();
                        this.hideDialog();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Creation failed. Please try again.', life: 3000 });
                    }
                },
                error: (err: HttpErrorResponse) => this.messageService.add({ severity: 'error', summary: 'Error', detail: this.errorText(err, 'Creation failed'), life: 5000 })
            });
        }
    }
}
