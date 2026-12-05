import { Component, OnInit } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { CareerPageService } from '../../services/career.service';
import { CareerPageData } from '../../models/website.model';

@Component({
    selector: 'app-career-intro',
    imports: [PageGuideComponent, CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, ToastModule],
    providers: [MessageService],
    templateUrl: './career-page.html'
})
export class CareerPage implements OnInit {
    form!: FormGroup;
    loading = false;
    saving = false;

    constructor(
        private service: CareerPageService,
        private fb: FormBuilder,
        private messageService: MessageService
    ) {
        this.form = this.fb.group({
            title_en: ['Careers', Validators.required],
            title_bn: [''],
            description_en: [''],
            description_bn: [''],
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
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }
        this.saving = true;
        const payload: CareerPageData = { ...this.form.value };
        this.service.save(payload).subscribe({
            next: (res) => {
                this.saving = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Career page saved successfully.', life: 3000 });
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
