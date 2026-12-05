import { Component, OnInit } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { FileUploadHandlerEvent, FileUploadModule } from 'primeng/fileupload';
import { ImageModule } from 'primeng/image';
import { InputTextModule } from 'primeng/inputtext';
import { SplitterModule } from 'primeng/splitter';
import { FormsModule } from '@angular/forms';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { DialogService, DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { environment } from '@/environments/environment';
import { maxFileSize } from '@/shared/constants/util.constant';
import { FileType, ProductOnboardStatus } from '@/product/models/product.model';
import { AttachmentService } from '@/shared/services/attachment.service';
import { ApiResponse } from '@/store/master/master.interface';
import { MessageService } from 'primeng/api';
import { PropertyMou } from '../property-mou/property-mou';

const API_BASE = environment.apiBaseUrl;
const MEDIA_URL = environment.mediaUrl;

export interface MediaImageItem {
    /** URL for preview (blob: URL for new files, full server URL for existing) */
    previewUrl: string;
    /** True = came from server; false = newly selected by user */
    isExisting: boolean;
    /** Relative filename on the server (only when isExisting = true) */
    filename?: string;
    /** The actual File object (only when isExisting = false) */
    file?: File;
}

@Component({
    selector: 'app-property-media',
    imports: [FormsModule, ButtonModule, CardModule, FileUploadModule, SplitterModule, ImageModule, InputTextModule, DialogModule, MessageModule, ProgressSpinnerModule],
    templateUrl: './property-media.html',
    styleUrl: './property-media.scss'
})
export class PropertyMedia implements OnInit {
    defaultImg = '/images/media/upload.png';
    defaultNoImg = '/images/media/no-image.png';

    apiUrl = (path: string) => `${API_BASE}/${path}`;
    mediaUrl = (path: string) => `${MEDIA_URL}/${path}`;
    fakeUploadUrl = this.apiUrl('attachment/fake-upload');

    maxFileSize = maxFileSize;

    isLoading = false;
    visible = true;
    isUploading = false;
    submit = false;

    mediaType = FileType;

    // ── Display state ─────────────────────────────────────────────────────
    thumbnail: string | null = this.defaultImg;
    floorPlan: string | null = this.defaultImg;
    propertyImages: MediaImageItem[] = [];

    vedioUrl1 = '';
    vedioUrl2 = '';
    vedioUrl3 = '';

    // ── New files picked by the user ──────────────────────────────────────
    thumbnailFile: File | null = null;
    floorPlanFile: File | null = null;

    // ── Original server state (for change detection — never re-fetched) ───
    private existingThumbnailFilename: string | null = null;
    private existingFloorPlanFilename: string | null = null;
    private originalImageCount = 0;
    private originalVideoUrls = { url1: '', url2: '', url3: '' };

    constructor(
        public ref: DynamicDialogRef,
        public config: DynamicDialogConfig,
        public dialogService: DialogService,
        private attachmentService: AttachmentService,
        private messageService: MessageService
    ) {}

    ngOnInit() {
        if (!this.config.data?.mediaData) return;

        const mediaFiles: any[] = this.config.data.mediaData;

        // Thumbnail
        const thumbFile = mediaFiles.find((m) => m.mediaType === FileType.Thumbnail);
        if (thumbFile?.url && thumbFile.url !== 'undefined') {
            this.existingThumbnailFilename = thumbFile.url;
            this.thumbnail = this.mediaUrl(thumbFile.url);
        }

        // Floor Plan
        const fpFile = mediaFiles.find((m) => m.mediaType === FileType.FloorPlan);
        if (fpFile?.url && fpFile.url !== 'undefined') {
            this.existingFloorPlanFilename = fpFile.url;
            this.floorPlan = this.mediaUrl(fpFile.url);
        }

        // Property Images
        const imageFiles = mediaFiles.filter((m) => m.mediaType === FileType.Image && m.url !== 'undefined');
        this.propertyImages = imageFiles.map((img) => ({
            previewUrl: this.mediaUrl(img.url),
            isExisting: true,
            filename: img.url
        }));
        this.originalImageCount = this.propertyImages.length;

        // Videos
        const videoFiles = mediaFiles.filter((m) => m.mediaType === FileType.Video && m.url !== 'undefined');
        this.vedioUrl1 = videoFiles[0]?.url ?? '';
        this.vedioUrl2 = videoFiles[1]?.url ?? '';
        this.vedioUrl3 = videoFiles[2]?.url ?? '';
        this.originalVideoUrls = { url1: this.vedioUrl1, url2: this.vedioUrl2, url3: this.vedioUrl3 };
    }

    // ── File upload events ────────────────────────────────────────────────

    onUploadAuto(event: FileUploadHandlerEvent, mediaType: FileType) {
        if (mediaType === this.mediaType.Thumbnail) {
            this.thumbnailFile = event.files[0];
            this.thumbnail = URL.createObjectURL(this.thumbnailFile);
        }

        if (mediaType === this.mediaType.FloorPlan) {
            this.floorPlanFile = event.files[0];
            this.floorPlan = URL.createObjectURL(this.floorPlanFile);
        }

        if (mediaType === this.mediaType.Image) {
            // Append new images — existing ones are kept in the array
            event.files.forEach((f) => {
                this.propertyImages.push({
                    previewUrl: URL.createObjectURL(f),
                    isExisting: false,
                    file: f
                });
            });
        }

        this.isUploading = false;
    }

    onBeforeUpload() {
        this.isUploading = true;
    }

    onError(event: any) {
        console.error('Upload failed', event);
        this.isUploading = false;
    }

    removeImage(index: number) {
        this.propertyImages.splice(index, 1);
    }

    onCancel() {
        this.visible = false;
        this.ref?.close();
    }

    onSkip() {
        this.ref.close();
        this.ref = this.dialogService.open(PropertyMou, this.config);
    }

    // ── Save ──────────────────────────────────────────────────────────────

    onSave() {
        this.submit = true;

        const hasThumbnail = this.thumbnailFile != null || this.existingThumbnailFilename != null;
        const hasImages = this.propertyImages.length > 0;

        if (!hasThumbnail || !hasImages) {
            this.messageService.add({
                severity: 'error',
                summary: 'Validation Error',
                detail: 'Thumbnail and at least one property image are required.'
            });
            return;
        }

        // Skip API call if nothing actually changed
        if (!this.hasChanges()) {
            this.ref?.close();
            return;
        }

        this.isLoading = true;
        const formData = new FormData();
        formData.append('property_id', this.config.data.propertyId);

        // ── Thumbnail ─────────────────────────────────────────────────────
        if (this.thumbnailFile) {
            // New file — replace existing
            formData.append('files', this.thumbnailFile, this.thumbnailFile.name);
            formData.append('file_types', FileType.Thumbnail.toString());
            formData.append('sorts', '1');
        } else if (this.existingThumbnailFilename) {
            // Unchanged — tell backend to keep it by filename (no blob re-fetch needed)
            formData.append('existing_thumbnail', this.existingThumbnailFilename);
        }

        // ── Floor Plan ────────────────────────────────────────────────────
        if (this.floorPlanFile) {
            formData.append('files', this.floorPlanFile, this.floorPlanFile.name);
            formData.append('file_types', FileType.FloorPlan.toString());
            formData.append('sorts', '2');
        } else if (this.existingFloorPlanFilename) {
            formData.append('existing_floorplan', this.existingFloorPlanFilename);
        }

        // ── Property Images ───────────────────────────────────────────────
        // New images → files[];  kept existing images → existing_images[] (by filename)
        // Removed existing images → simply omitted from both lists → backend will delete them
        for (const img of this.propertyImages) {
            if (!img.isExisting && img.file) {
                formData.append('files', img.file, img.file.name);
                formData.append('file_types', FileType.Image.toString());
                formData.append('sorts', '3');
            } else if (img.isExisting && img.filename) {
                // Append same key multiple times → string[] on server
                formData.append('existing_images', img.filename);
            }
        }

        // ── Video URLs ────────────────────────────────────────────────────
        formData.append('vidoe_url1', this.vedioUrl1 ?? '');
        formData.append('vidoe_url2', this.vedioUrl2 ?? '');
        formData.append('vidoe_url3', this.vedioUrl3 ?? '');

        this.attachmentService.uploadImageVedio(formData).subscribe({
            next: (response: ApiResponse<any>) => {
                if (response.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Saved',
                        detail: 'Pictures & Videos saved successfully!'
                    });
                    this.ref?.close(ProductOnboardStatus.VisualDone);
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: response.data?.message || 'Action failed.'
                    });
                }
                this.isLoading = false;
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong.'
                });
                this.isLoading = false;
            }
        });
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private hasChanges(): boolean {
        const thumbnailChanged = this.thumbnailFile != null;
        const floorPlanChanged = this.floorPlanFile != null;
        const hasNewImages = this.propertyImages.some((img) => !img.isExisting);
        const existingImagesRemoved = this.propertyImages.filter((img) => img.isExisting).length < this.originalImageCount;
        const videosChanged = this.vedioUrl1 !== this.originalVideoUrls.url1 || this.vedioUrl2 !== this.originalVideoUrls.url2 || this.vedioUrl3 !== this.originalVideoUrls.url3;

        return thumbnailChanged || floorPlanChanged || hasNewImages || existingImagesRemoved || videosChanged;
    }
}
