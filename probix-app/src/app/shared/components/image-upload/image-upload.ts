import { Component, EventEmitter, forwardRef, inject, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { environment } from '@/environments/environment';
import { WebsiteUploadService } from '@/website-management/services/website-upload.service';
import { IMAGE_SPECS, ImageSpec } from './image-specs';

/**
 * The one image (or video) upload box of the admin. Form-control compatible (`<app-image-upload formControlName="image_url" spec="about-leader" />`);
 * the value is the stored path (relative to /uploads, or a full link).
 *  - `spec` (see image-specs.ts) draws the preview frame in the SAME ratio the website uses, so the preview shows what is cropped, and tells the
 *    editor the size to upload and where the picture appears. After the picture loads it warns when it would be cropped a lot or is too small.
 *  - Replace and Remove are always visible under the picture (not hidden behind a hover).
 *  - `multiple` + `(uploadedMany)` is for galleries: every file is uploaded and its path emitted, nothing is stored in the control.
 */
@Component({
    selector: 'app-image-upload',
    imports: [CommonModule],
    providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => ImageUpload), multi: true }],
    template: `
        <div class="flex w-full max-w-lg flex-col gap-2">
            <div
                class="relative flex w-full items-center justify-center overflow-hidden border-2 transition-colors"
                [ngClass]="[boxWidth, round ? 'rounded-full' : 'rounded-xl', value && !multiple ? 'border-solid border-surface-200 bg-surface-100 dark:border-surface-700 dark:bg-surface-800' : 'border-dashed', dragging ? 'border-primary bg-primary/5' : value && !multiple ? '' : 'border-surface-300 dark:border-surface-600']"
                [style.aspect-ratio]="ratio"
                (dragover)="onDrag($event, true)"
                (dragleave)="onDrag($event, false)"
                (drop)="onDrop($event)"
            >
                @if (value && !multiple) {
                    @if (kind === 'video') {
                        <video [src]="url(value)" class="h-full w-full object-cover" muted playsinline controls></video>
                    } @else {
                        <img [src]="url(value)" alt="" class="h-full w-full" [ngClass]="fit === 'contain' ? 'object-contain p-2' : 'object-cover'" (load)="onLoaded($event)" />
                    }
                } @else {
                    <button type="button" class="flex h-full w-full flex-col items-center justify-center gap-1 p-3 text-center text-muted-color enabled:hover:text-primary disabled:cursor-not-allowed" [disabled]="disabled || uploading" (click)="file.click()">
                        <i class="pi text-2xl" [ngClass]="uploading ? 'pi-spin pi-spinner' : kind === 'video' ? 'pi-video' : 'pi-cloud-upload'"></i>
                        <span class="text-sm font-medium">{{ uploading ? 'Uploading...' : multiple ? 'Drop images here or click to add' : 'Drop ' + (kind === 'video' ? 'a video' : 'an image') + ' here or click to browse' }}</span>
                    </button>
                }
                @if (uploading && value && !multiple) {
                    <div class="absolute inset-0 grid place-items-center bg-black/50 text-white"><i class="pi pi-spin pi-spinner text-2xl"></i></div>
                }
            </div>

            <!-- always visible actions -->
            @if (!disabled && value && !multiple) {
                <div class="flex flex-wrap gap-2">
                    <button type="button" class="inline-flex items-center gap-1 rounded-md border border-surface-300 px-3 py-1.5 text-sm font-medium hover:bg-surface-100 dark:border-surface-600 dark:hover:bg-surface-800" [disabled]="uploading" (click)="file.click()"><i class="pi pi-refresh"></i>Replace</button>
                    <button type="button" class="inline-flex items-center gap-1 rounded-md border border-red-300 px-3 py-1.5 text-sm font-medium text-red-600 hover:bg-red-50 dark:border-red-800 dark:hover:bg-red-950/30" [disabled]="uploading" (click)="clear()"><i class="pi pi-trash"></i>Remove</button>
                </div>
            }

            <input #file type="file" class="hidden" [accept]="accept" [multiple]="multiple" (change)="onPick($event)" />

            @if (error) {
                <small class="text-red-500">{{ error }}</small>
            } @else if (checkText && value && !multiple) {
                <small [ngClass]="checkOk ? 'text-green-600' : 'text-amber-600'"><i class="pi mr-1" [ngClass]="checkOk ? 'pi-check-circle' : 'pi-exclamation-triangle'"></i>{{ checkText }}</small>
            }

            <!-- what the website needs -->
            @if (info) {
                <small class="rounded-md bg-surface-100 px-2 py-1.5 text-muted-color dark:bg-surface-800">
                    <b>{{ info.label }}</b>, upload <b>{{ info.size }}</b>.<br />Shows on: {{ info.where }}.
                    @if (info.fit === 'cover') { <br />The website fills the frame, so the edges can be cropped. }
                    @if (info.note) { <br />{{ info.note }} }
                </small>
            } @else if (hint) {
                <small class="text-muted-color">{{ hint }}</small>
            }
        </div>
    `
})
export class ImageUpload implements ControlValueAccessor {
    private uploader = inject(WebsiteUploadService);

    @Input() kind: 'image' | 'video' = 'image';
    /** the website frame of this picture (key of IMAGE_SPECS): drives the preview ratio, the size advice and the checks */
    @Input() spec = '';
    /** shape when there is no spec */
    @Input() variant: 'photo' | 'logo' | 'avatar' | 'banner' = 'photo';
    /** one line under the box when there is no spec */
    @Input() hint = '';
    @Input() maxMb = 10;
    @Input() multiple = false;
    @Output() uploadedMany = new EventEmitter<string[]>();

    value = '';
    disabled = false;
    uploading = false;
    dragging = false;
    error = '';
    checkText = '';
    checkOk = true;

    private onChange: (v: string) => void = () => undefined;
    private onTouched: () => void = () => undefined;

    get info(): ImageSpec | undefined {
        return this.spec ? IMAGE_SPECS[this.spec] : undefined;
    }

    get accept(): string {
        return this.kind === 'video' ? 'video/mp4' : 'image/jpeg,image/png,image/webp,image/gif';
    }

    get ratio(): string {
        if (this.info) return this.info.ratio;
        if (this.variant === 'avatar') return '1 / 1';
        if (this.variant === 'logo') return '3 / 2';
        if (this.variant === 'banner') return '16 / 5';
        return '16 / 9';
    }

    get round(): boolean {
        return this.info ? !!this.info.round : this.variant === 'avatar';
    }

    get fit(): 'cover' | 'contain' {
        return this.info ? this.info.fit : this.variant === 'logo' ? 'contain' : 'cover';
    }

    /** portrait and square frames stay small, wide frames can be wider */
    get boxWidth(): string {
        const [w, h] = this.ratio.split('/').map((x) => parseFloat(x));
        return h >= w ? 'max-w-56' : 'max-w-lg';
    }

    url(path: string): string {
        return /^https?:/i.test(path) ? path : `${environment.mediaUrl}/${path.replace(/^\//, '')}`;
    }

    writeValue(v: string | null): void {
        this.value = v ?? '';
        if (!this.value) this.checkText = '';
    }
    registerOnChange(fn: (v: string) => void): void {
        this.onChange = fn;
    }
    registerOnTouched(fn: () => void): void {
        this.onTouched = fn;
    }
    setDisabledState(d: boolean): void {
        this.disabled = d;
    }

    /** compares the loaded picture with what the website needs */
    onLoaded(e: Event): void {
        const img = e.target as HTMLImageElement;
        const s = this.info;
        if (!s || !img.naturalWidth || !img.naturalHeight) {
            this.checkText = '';
            return;
        }
        const [tw, th] = s.ratio.split('/').map((x) => parseFloat(x));
        const target = tw / th;
        const actual = img.naturalWidth / img.naturalHeight;
        const size = `${img.naturalWidth} x ${img.naturalHeight} px`;
        const problems: string[] = [];
        if (img.naturalWidth < s.minWidth) problems.push(`it is small (${size}): it may look blurry, use at least ${s.minWidth} px wide`);
        if (s.fit === 'cover' && Math.abs(Math.log(actual / target)) > 0.2) problems.push(`its shape (${actual.toFixed(2)}:1) differs from the frame (${s.label}), so the edges will be cropped`);
        this.checkOk = problems.length === 0;
        this.checkText = this.checkOk ? `Good: ${size} fits the frame.` : `Check: ${problems.join('; and ')}.`;
    }

    onDrag(e: DragEvent, over: boolean): void {
        e.preventDefault();
        if (!this.disabled) this.dragging = over;
    }

    onDrop(e: DragEvent): void {
        e.preventDefault();
        this.dragging = false;
        if (this.disabled || this.uploading) return;
        this.handle(Array.from(e.dataTransfer?.files ?? []));
    }

    onPick(e: Event): void {
        const input = e.target as HTMLInputElement;
        this.handle(Array.from(input.files ?? []));
        input.value = '';
    }

    clear(): void {
        this.value = '';
        this.checkText = '';
        this.onChange('');
        this.onTouched();
    }

    private check(f: File): string | null {
        const ok = this.kind === 'video' ? /\.mp4$/i.test(f.name) : /\.(jpe?g|png|webp|gif)$/i.test(f.name);
        if (!ok) return this.kind === 'video' ? 'Please choose an MP4 video.' : 'Please choose a JPG, PNG or WebP image.';
        if (f.size > this.maxMb * 1024 * 1024) return `${f.name} is larger than ${this.maxMb} MB. Please compress it first.`;
        return null;
    }

    private handle(files: File[]): void {
        this.error = '';
        if (!files.length) return;
        const list = this.multiple ? files : files.slice(0, 1);
        for (const f of list) {
            const problem = this.check(f);
            if (problem) {
                this.error = problem;
                return;
            }
        }
        this.uploading = true;
        const done: string[] = [];
        const next = (i: number) => {
            if (i >= list.length) {
                this.uploading = false;
                if (this.multiple) this.uploadedMany.emit(done);
                return;
            }
            this.uploader.upload(list[i]).subscribe({
                next: (res) => {
                    if (res.success && res.data) {
                        done.push(res.data.url);
                        if (!this.multiple) {
                            this.value = res.data.url;
                            this.onChange(this.value);
                            this.onTouched();
                        }
                        next(i + 1);
                    } else {
                        this.uploading = false;
                        this.error = 'Upload failed. Please try again.';
                    }
                },
                error: (e) => {
                    this.uploading = false;
                    this.error = e?.error?.message || 'Upload failed. Please try again.';
                }
            });
        };
        next(0);
    }
}
