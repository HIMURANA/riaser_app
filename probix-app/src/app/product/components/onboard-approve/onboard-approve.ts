import { OnboardActivity, OnboardApprovalRequest, ProductOnboardStatus } from '@/product/models/product.model';
import { ProductService } from '@/product/services/product.service';
import { ApiResponse } from '@/store/master/master.interface';
import { Component } from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';

@Component({
    selector: 'app-onboard-approve',
    imports: [FormsModule, InputTextModule, DialogModule, MessageModule, ButtonModule, ToggleSwitchModule, InputIconModule, IconFieldModule, TextareaModule],
    templateUrl: './onboard-approve.html',
    styleUrl: './onboard-approve.scss'
})
export class OnboardApprove {
    visible = true;
    isLoading = false;

    propertyId?: string;
    isPublishToWeb = false;
    propertyTitle = '';

    constructor(
        private productService: ProductService,
        private messageService: MessageService,
        public ref: DynamicDialogRef,
        public config: DynamicDialogConfig
    ) {}

    onDialogClose() {
        this.ref.close();
    }

    onBoardRequest() {
        if (this.config.data.propertyId) {
            this.isLoading = true;

            const onboardApproval: OnboardApprovalRequest = {
                productId: this.config.data.propertyId!,
                propertyId: this.propertyId!,
                isPublished: this.isPublishToWeb,
                title: this.propertyTitle
            };

            this.productService.approveOnboard(onboardApproval).subscribe({
                next: (response: ApiResponse<any>) => {
                    if (response.success) {
                        this.messageService.add({
                            severity: 'success',
                            detail: 'Product Onboard success!'
                        });

                        this.ref.close(ProductOnboardStatus.OnboardRequest);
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
    }
}
