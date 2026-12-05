import { environment } from '@/environments/environment';
import { FileType, ProductOnboardStatus } from '@/product/models/product.model';
import { maxFileSize } from '@/shared/constants/util.constant';
import { AttachmentService } from '@/shared/services/attachment.service';
import { ApiResponse } from '@/store/master/master.interface';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { DialogService, DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { FileUploadHandlerEvent, FileUploadModule } from 'primeng/fileupload';
import { ImageModule } from 'primeng/image';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { SplitterModule } from 'primeng/splitter';
import { OnboardRequest } from '../onboard-request/onboard-request';

const API_BASE = environment.apiBaseUrl;

@Component({
    selector: 'app-property-mou',
    imports: [FormsModule, ButtonModule, CardModule, FileUploadModule, SplitterModule, ImageModule, InputTextModule, DialogModule, MessageModule, ProgressSpinnerModule],
    templateUrl: './property-mou.html',
    styleUrl: './property-mou.scss'
})
export class PropertyMou {
    defaultImg = '/images/media/upload.png';

    apiUrl = (path: string) => `${API_BASE}/${path}`;
    fakeUploadUrl = this.apiUrl('attachment/fake-upload');

    maxFileSize = maxFileSize;

    submit = false;
    isLoading = false;
    visible = true;
    isUploading = false;

    mouFiles: string[] = [];
    files: File[] = [];

    constructor(
        public ref: DynamicDialogRef,
        public config: DynamicDialogConfig,
        public dialogService: DialogService,
        private attachmentService: AttachmentService,
        private messageService: MessageService
    ) {}

    onUploadAuto(event: FileUploadHandlerEvent) {
        event.files.forEach((file) => {
            this.mouFiles.push(URL.createObjectURL(file));
            this.files.push(file);
        });

        this.isUploading = false;
    }

    onBeforeUpload() {
        // show loader before upload starts
        console.log('show loader before upload starts :');
        this.isUploading = true;
    }

    onError(event: any) {
        console.error('Upload failed', event);
        // hide loader if failed
        this.isUploading = false;
    }

    onCancel() {
        this.visible = false;
        this.ref?.close();
    }

    onSkip() {
        this.ref.close();
        this.ref = this.ref = this.dialogService.open(OnboardRequest, this.config);
    }

    onSave() {
        this.submit = true;
        this.isLoading = true;

        const formData = new FormData();
        formData.append('property_id', this.config.data.propertyId);
        formData.append('file_type', FileType.MouFile.toString());

        for (const file of this.files) {
            formData.append('files', file, file.name);
        }

        this.attachmentService.upload(formData).subscribe({
            next: (response: ApiResponse<any>) => {
                if (response.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Added',
                        detail: 'Mou Files add successfully!'
                    });

                    this.ref?.close(ProductOnboardStatus.MouDone);
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: response.data.message || 'Action failed.'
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

    isImage(file: string) {
        return /\.(jpg|jpeg|png|gif)$/i.test(file);
    }

    removeImage(index: number) {
        this.mouFiles.splice(index, 1);
    }
}
