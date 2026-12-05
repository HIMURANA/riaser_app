import { Component, OnInit } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { ImageUpload } from '@/shared/components/image-upload/image-upload';
import { RichText } from '@/shared/components/rich-text/rich-text';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { AccordionModule } from 'primeng/accordion';
import { AboutUsService } from '../../services/about-us.service';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { AboutUsData } from '../../models/website.model';
import { environment } from '@/environments/environment';

@Component({
    selector: 'app-about-us',
    imports: [PageGuideComponent, ImageUpload, CommonModule, RichText, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, ToastModule, AccordionModule],
    providers: [MessageService],
    templateUrl: './about-us.html'
})
export class AboutUs implements OnInit {
    mediaUrl = environment.mediaUrl;
    form!: FormGroup;
    loading = false;
    saving = false;
    uploadingField: string | null = null;

    constructor(
        private service: AboutUsService,
        private uploadService: WebsiteUploadService,
        private fb: FormBuilder,
        private messageService: MessageService
    ) {
        this.form = this.fb.group({
            page_title_en: ['About Us', Validators.required],
            page_title_bn: [''],
            page_banner_image: [''],
            our_story_title_en: [''],
            our_story_title_bn: [''],
            our_story_en: [''],
            our_story_bn: [''],
            our_story_image: [''],
            mission_title_en: [''],
            mission_title_bn: [''],
            mission_en: [''],
            mission_bn: [''],
            mission_image: [''],
            vision_title_en: [''],
            vision_title_bn: [''],
            vision_en: [''],
            vision_bn: [''],
            vision_image: [''],
            video_link: [''],
            why_us_title_en: [''],
            why_us_title_bn: [''],
            gallery_title_en: [''],
            gallery_title_bn: [''],
            data_title1_en: [''],
            data_title1_bn: [''],
            data1_en: [''],
            data1_bn: [''],
            data_title2_en: [''],
            data_title2_bn: [''],
            data2_en: [''],
            data2_bn: [''],
            data_title3_en: [''],
            data_title3_bn: [''],
            data3_en: [''],
            data3_bn: [''],
            data_title4_en: [''],
            data_title4_bn: [''],
            data4_en: [''],
            data4_bn: [''],
            master_mind_title_en: [''],
            master_mind_title_bn: [''],
            master_mind_name_en: [''],
            master_mind_name_bn: [''],
            master_mind_designation_en: [''],
            master_mind_designation_bn: [''],
            master_mind_text_en: [''],
            master_mind_text_bn: [''],
            master_mind_image: [''],
            second_master_mind_title_en: [''],
            second_master_mind_title_bn: [''],
            second_master_mind_name_en: [''],
            second_master_mind_name_bn: [''],
            second_master_mind_designation_en: [''],
            second_master_mind_designation_bn: [''],
            second_master_mind_text_en: [''],
            second_master_mind_text_bn: [''],
            second_master_mind_image: [''],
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
                if (res.success && res.data) {
                    this.form.patchValue(res.data);
                }
            },
            error: () => {
                this.loading = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load content' });
            }
        });
    }

    onFileSelect(event: Event, field: string) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;
        this.uploadingField = field;
        this.uploadService.upload(file).subscribe({
            next: (res) => {
                this.uploadingField = null;
                if (res.success && res.data) this.form.patchValue({ [field]: res.data.url });
            },
            error: () => (this.uploadingField = null)
        });
    }

    imageUrl(path?: string | null): string {
        return path ? `${this.mediaUrl}/${path}` : '';
    }

    save() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        this.saving = true;
        const payload: AboutUsData = { ...this.form.value };
        this.service.save(payload).subscribe({
            next: (res) => {
                this.saving = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'About Us page saved successfully.', life: 3000 });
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
