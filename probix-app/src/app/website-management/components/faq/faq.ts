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
import { TextareaModule } from 'primeng/textarea';
import { InputNumberModule } from 'primeng/inputnumber';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { InputIconModule } from 'primeng/inputicon';
import { IconFieldModule } from 'primeng/iconfield';
import { TagModule } from 'primeng/tag';
import { MultiSelectModule } from 'primeng/multiselect';
import { FaqService } from '../../services/faq.service';
import { Faq as IFaq, FaqRequest } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-faq',
    imports: [
        PageGuideComponent,
        CommonModule,
        ReactiveFormsModule,
        TableModule,
        ButtonModule,
        ToolbarModule,
        DialogModule,
        InputTextModule,
        TextareaModule,
        InputNumberModule,
        ToggleSwitchModule,
        ToastModule,
        ConfirmDialogModule,
        InputIconModule,
        IconFieldModule,
        TagModule,
        MultiSelectModule
    ],
    providers: [MessageService, ConfirmationService],
    templateUrl: './faq.html'
})
export class Faq implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    @ViewChild('dt') dt!: Table;

    /** Pages of the new public website that can show an FAQ. */
    pageOptions = [
        { label: 'Home page', value: 'home' },
        { label: 'Properties page', value: 'properties' },
        { label: 'Loan calculator', value: 'loan' },
        { label: 'Property guide', value: 'guides' },
        { label: 'Home loan service', value: 'home-loan' },
        { label: 'Interior service', value: 'interior' },
        { label: 'Land calculator', value: 'land' }
    ];
    pageLabel = (key: string) => this.pageOptions.find((p) => p.value === key)?.label ?? key;
    pagesOf = (faq: IFaq): string[] =>
        (faq.pages ?? '')
            .split(',')
            .map((p) => p.trim())
            .filter(Boolean);

    faqs: IFaq[] = [];
    loading = false;

    faqDialog = false;
    faqForm!: FormGroup;
    isEditMode = false;
    currentEditId?: number;

    constructor(
        private faqService: FaqService,
        private fb: FormBuilder,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {
        this.createForm();
    }

    ngOnInit(): void {
        this.loadFaqs();
    }

    createForm() {
        this.faqForm = this.fb.group({
            question_en: ['', [Validators.required, Validators.maxLength(1000)]],
            question_bn: ['', [Validators.maxLength(1000)]],
            answer_en: [''],
            answer_bn: [''],
            faq_type: ['general', [Validators.maxLength(100)]],
            pages: [[] as string[]],
            serial_no: [1],
            status: [true]
        });
    }

    loadFaqs() {
        this.loading = true;
        this.faqService.getAll().subscribe({
            next: (res) => {
                this.faqs = res.success && res.data ? res.data : [];
                this.loading = false;
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load FAQs' });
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
        this.faqForm.reset({ faq_type: 'general', pages: [], serial_no: 1, status: true });
        this.faqDialog = true;
    }

    editFaq(faq: IFaq) {
        this.isEditMode = true;
        this.currentEditId = faq.id;
        this.faqForm.patchValue({
            question_en: faq.question_en,
            question_bn: faq.question_bn ?? '',
            answer_en: faq.answer_en ?? '',
            answer_bn: faq.answer_bn ?? '',
            faq_type: faq.faq_type ?? 'general',
            pages: this.pagesOf(faq),
            serial_no: faq.serial_no ?? 1,
            status: faq.status
        });
        this.faqDialog = true;
    }

    deleteFaq(faq: IFaq) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete <strong>${faq.question_en}</strong>?`,
            header: 'Delete FAQ',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.faqService.delete(faq.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'FAQ removed.', life: 3000 });
                            this.loadFaqs();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete FAQ', life: 3000 })
                });
            }
        });
    }

    hideDialog() {
        this.faqDialog = false;
    }

    saveFaq() {
        if (this.faqForm.invalid) {
            this.faqForm.markAllAsTouched();
            return;
        }

        const payload: FaqRequest = { ...this.faqForm.value, pages: ((this.faqForm.value.pages as string[]) ?? []).join(',') };

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.faqService.update(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'FAQ updated successfully.', life: 3000 });
                        this.loadFaqs();
                        this.hideDialog();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed. Please try again.', life: 3000 });
                    }
                },
                error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed', life: 3000 })
            });
        } else {
            this.faqService.add(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'FAQ created successfully.', life: 3000 });
                        this.loadFaqs();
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
