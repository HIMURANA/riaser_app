import { OnboardActivity, ProductOnboardStatus } from '@/product/models/product.model';
import { ProductService } from '@/product/services/product.service';
import { ApiResponse } from '@/store/master/master.interface';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';

@Component({
    selector: 'app-onboard-request',
    imports: [FormsModule, DialogModule, MessageModule, ButtonModule, ToggleSwitchModule, InputIconModule, IconFieldModule, TextareaModule],
    templateUrl: './onboard-request.html',
    styleUrl: './onboard-request.scss'
})
export class OnboardRequest {
    visible = true;
    isLoading = false;

    remarks = '';
    dataChecked = false;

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

            const onboardActivity: OnboardActivity = {
                productIds: [this.config.data.propertyId!],
                status: ProductOnboardStatus.OnboardRequest,
                remarks: this.remarks
            };

            this.productService.addOnboardActivity(onboardActivity).subscribe({
                next: (response: ApiResponse<any>) => {
                    if (response.success) {
                        this.messageService.add({
                            severity: 'success',
                            detail: 'Product Onboard request success!'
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
