import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';

export interface AttachmentPreviewTarget {
    url: string;
    name?: string | null;
}

/**
 * Drop-in preview modal for any uploaded attachment (NID, certificate, CV, ...).
 * Usage: <app-attachment-preview [(target)]="previewTarget" /> and set
 * `previewTarget = { url, name }` from a "Preview" button elsewhere in the page.
 */
@Component({
    selector: 'app-attachment-preview',
    standalone: true,
    imports: [CommonModule, DialogModule, ButtonModule],
    templateUrl: './attachment-preview.html',
    styleUrl: './attachment-preview.scss'
})
export class AttachmentPreview {
    @Input() target: AttachmentPreviewTarget | null = null;
    @Output() targetChange = new EventEmitter<AttachmentPreviewTarget | null>();

    constructor(private sanitizer: DomSanitizer) {}

    get visible(): boolean {
        return !!this.target;
    }

    close() {
        this.targetChange.emit(null);
    }

    get displayName(): string {
        return this.target?.name || this.fileNameFromUrl(this.target?.url) || 'Attachment';
    }

    get isImage(): boolean {
        return /\.(jpe?g|png|gif|webp|bmp)$/i.test(this.target?.url ?? '');
    }

    get isPdf(): boolean {
        return /\.pdf$/i.test(this.target?.url ?? '');
    }

    get safePdfUrl(): SafeResourceUrl | null {
        if (!this.target?.url) return null;
        return this.sanitizer.bypassSecurityTrustResourceUrl(this.target.url);
    }

    private fileNameFromUrl(url?: string | null): string | null {
        if (!url) return null;
        const parts = url.split('/');
        return parts[parts.length - 1] || null;
    }
}
