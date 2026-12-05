import { Component, OnInit } from '@angular/core';
import { RichText } from '@/shared/components/rich-text/rich-text';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { EditorModule } from 'primeng/editor';
import { ToastModule } from 'primeng/toast';
import { PrivacyPolicyService } from '../../services/privacy-policy.service';
import { PrivacyPolicyData } from '../../models/website.model';

@Component({
    selector: 'app-privacy-policy',
    imports: [RichText, PageGuideComponent, CommonModule, ReactiveFormsModule, ButtonModule, EditorModule, ToastModule],
    providers: [MessageService],
    templateUrl: './privacy-policy.html'
})
export class PrivacyPolicy implements OnInit {
    form!: FormGroup;
    loading = false;
    saving = false;

    constructor(
        private service: PrivacyPolicyService,
        private fb: FormBuilder,
        private messageService: MessageService
    ) {
        this.form = this.fb.group({
            policy_en: [''],
            policy_bn: [''],
            status: [true]
        });
    }

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.loading = true;
        this.service.get().subscribe({
            next: (res) => {
                this.loading = false;
                if (res.success && res.data) this.form.patchValue(res.data);
            },
            error: () => {
                this.loading = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load content' });
            }
        });
    }

    save() {
        this.saving = true;
        const payload: PrivacyPolicyData = { ...this.form.value };
        this.service.save(payload).subscribe({
            next: (res) => {
                this.saving = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Privacy policy saved successfully.', life: 3000 });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Save failed. Please try again.', life: 3000 });
                }
            },
            error: () => {
                this.saving = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Save failed', life: 3000 });
            }
        });
    }
}
