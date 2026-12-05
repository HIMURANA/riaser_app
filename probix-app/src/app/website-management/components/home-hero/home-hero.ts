import { ActivatedRoute } from '@angular/router';
import { Component, inject, Input, OnChanges, OnInit, SimpleChanges } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { InputNumberModule } from 'primeng/inputnumber';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { SelectButtonModule } from 'primeng/selectbutton';
import { ToastModule } from 'primeng/toast';
import { TagModule } from 'primeng/tag';
import { HeroMode, HeroSaveRequest, HeroSettings, HeroSettingsService, HeroSlide } from '../../services/hero-settings.service';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { ImageUpload } from '@/shared/components/image-upload/image-upload';
import { environment } from '@/environments/environment';

const MAX_SLIDES = 12;

@Component({
    selector: 'app-home-hero',
    imports: [PageGuideComponent, CommonModule, FormsModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, InputNumberModule, ToggleSwitchModule, SelectButtonModule, ToastModule, TagModule, ImageUpload],
    providers: [MessageService],
    templateUrl: './home-hero.html'
})
export class HomeHero implements OnInit, OnChanges {
    menuStore = inject(MenuStore);
    /** One editor for every banner: the Page Banners screen passes the page; the older routes say it in data.page ('home' | 'properties'). */
    @Input() page: string = inject(ActivatedRoute).snapshot.data['page'] ?? 'home';
    @Input() title = '';
    /** path of the page on the public site (for the "Shows on the website" link) */
    @Input() sitePath = '';
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    mediaUrl = environment.mediaUrl;
    maxSlides = MAX_SLIDES;

    modeOptions = [
        { label: 'Background video', value: 'video', icon: 'pi pi-video' },
        { label: 'Image slider', value: 'slider', icon: 'pi pi-images' }
    ];

    form!: FormGroup;
    slides: HeroSlide[] = [];
    loading = true;
    saving = false;
    uploading = false;
    exists = false;
    submitted = false;
    audit: Pick<HeroSettings, 'created' | 'updated'> = {};

    constructor(
        private service: HeroSettingsService,
        private uploadService: WebsiteUploadService,
        private fb: FormBuilder,
        private messages: MessageService
    ) {
        this.form = this.fb.group({
            mode: ['video' as HeroMode, Validators.required],
            video_path: [''],
            poster_path: [''],
            slide_interval_seconds: [5, [Validators.required, Validators.min(2), Validators.max(30)]],
            eyebrow_en: ['', Validators.maxLength(200)],
            eyebrow_bn: ['', Validators.maxLength(200)],
            title_en: ['', [Validators.required, Validators.maxLength(300)]],
            title_bn: ['', [Validators.required, Validators.maxLength(300)]],
            subtitle_en: ['', [Validators.required, Validators.maxLength(600)]],
            subtitle_bn: ['', [Validators.required, Validators.maxLength(600)]]
        });
    }

    get heading(): string {
        return this.title || (this.page === 'properties' ? 'Properties Page Banner' : this.page === 'home' ? 'Home Page Hero' : 'Page Banner');
    }

    get description(): string {
        return this.hasTexts
            ? 'The first section visitors see. Choose a background video or an image slider and set the headline in English and Bangla.'
            : 'The picture or video behind the heading at the top of this page. One image gives a still banner, several give a slideshow, or use a short video. Empty = the plain dark gold look.';
    }

    /** Every page banner owns its localized copy, matching the Property Banner editor. */
    get hasTexts(): boolean {
        return true;
    }

    get mode(): HeroMode {
        return this.form.value.mode;
    }

    get canWrite(): boolean {
        const can = (key: string) => this.menuStore.hasPermission(key, this.permissionEnum.Write);
        if (this.page === 'home') return can(this.contentKeyEnum.HomeHero);
        if ((this.page === 'properties' || this.page === 'add-property') && can(this.contentKeyEnum.ListingBanner)) return true;
        return ['page_banners', 'page_banners_properties', 'page_banners_projects', 'page_banners_guides', 'page_banners_services', 'page_banners_blog', 'page_banners_company'].some(can);
    }

    ngOnChanges(changes: SimpleChanges): void {
        if (changes['page'] && !changes['page'].firstChange) this.ngOnInit();
    }

    ngOnInit(): void {
        this.loading = true;
        this.exists = false;
        this.submitted = false;
        this.form.enable();
        this.form.reset({ mode: this.hasTexts ? 'video' : 'slider', video_path: '', poster_path: '', slide_interval_seconds: 5, eyebrow_en: '', eyebrow_bn: '', title_en: '', title_bn: '', subtitle_en: '', subtitle_bn: '' });
        // Every page banner requires its own localized title and subtitle.
        for (const c of ['title_en', 'title_bn', 'subtitle_en', 'subtitle_bn']) {
            const ctrl = this.form.get(c)!;
            ctrl.addValidators(Validators.required);
            ctrl.updateValueAndValidity({ emitEvent: false });
        }
        this.service.get(this.page).subscribe({
            next: (res) => {
                this.loading = false;
                const data = res.data;
                if (res.success && data?.settings) {
                    const { created, updated, ...settings } = data.settings;
                    this.form.patchValue(settings);
                    this.audit = { created, updated };
                    this.exists = true;
                }
                this.slides = data?.slides ?? [];
                if (!this.canWrite) this.form.disable();
            },
            error: () => {
                this.loading = false;
                this.toast('error', 'Failed to load the hero settings');
            }
        });
    }

    url(path?: string | null): string {
        return path ? `${this.mediaUrl}/${path}` : '';
    }

    isInvalid(name: string): boolean {
        const c = this.form.get(name);
        return !!c && c.invalid && (c.touched || this.submitted);
    }

    // --- slides ---------------------------------------------------------------------------------

    /** several images dropped at once (uploaded by the upload box) */
    addSlides(paths: string[]) {
        const room = MAX_SLIDES - this.slides.length;
        if (paths.length > room) this.toast('warn', `You can have up to ${MAX_SLIDES} images. Only the first ${room} were added.`);
        for (const p of paths.slice(0, Math.max(room, 0))) this.slides.push({ image_path: p, status: true });
    }

    move(i: number, delta: number) {
        const j = i + delta;
        if (j < 0 || j >= this.slides.length) return;
        [this.slides[i], this.slides[j]] = [this.slides[j], this.slides[i]];
    }

    removeSlide(i: number) {
        this.slides.splice(i, 1);
    }

    // --- save ------------------------------------------------------------------------------------

    private problems(): string[] {
        const v = this.form.getRawValue();
        const list: string[] = [];
        if (this.form.invalid) list.push('Fill the required fields marked with *.');
        if (v.mode === 'video' && !v.video_path) list.push('Upload a video, or switch to Image slider.');
        if (v.mode === 'slider' && !this.slides.some((s) => s.status)) list.push('Add at least one active image for the slider.');
        return list;
    }

    save() {
        this.submitted = true;
        this.form.markAllAsTouched();
        const problems = this.problems();
        if (problems.length) return this.toast('warn', problems.join(' '));

        const payload: HeroSaveRequest = { ...this.form.getRawValue(), slides: this.slides };
        this.saving = true;
        this.service.save(payload, this.page).subscribe({
            next: (res) => {
                this.saving = false;
                if (!res.success) return this.toast('error', res.message || 'Save failed');
                this.toast('success', this.exists ? 'Hero updated.' : 'Hero created.');
                this.ngOnInit();
            },
            error: (e) => {
                this.saving = false;
                this.toast('error', e?.error?.message || 'Save failed');
            }
        });
    }

    private toast(severity: 'success' | 'warn' | 'error', detail: string) {
        this.messages.add({ severity, summary: severity === 'success' ? 'Saved' : severity === 'warn' ? 'Check this' : 'Error', detail, life: 4500 });
    }
}
