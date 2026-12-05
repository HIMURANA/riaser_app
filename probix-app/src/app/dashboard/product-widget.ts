import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { LeadActivityStatus } from '@/lead-management/models/lead.model';
import { ProductOnboardStatus } from '@/product/models/product.model';
import { DashboardStore } from '@/store/master/dashboard-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';

@Component({
    selector: 'product-widget',
    imports: [CommonModule],
    standalone: true,
    template: `
        <div class="flex-1 min-w-[10rem] cursor-pointer transform transition duration-300 hover:scale-105" (click)="navigateTo('/product', productOnboardStatus.All)">
            <div class="card !bg-slate-600 text-white flex justify-between pt-6 h-full">
                <div class="overview-info">
                    <div class="m-0 mb-1 text-white font-semibold text-lg">Total Product</div>
                    <div class="m-0 text-white text-4xl font-semibold">{{ dashboardStore.data()?.totalProduct }}</div>
                </div>
                <i class="pi pi-building-columns !text-3xl"></i>
            </div>
        </div>
        <div class="flex-1 min-w-[10rem] cursor-pointer transform transition duration-300 hover:scale-105" (click)="navigateTo('product', productOnboardStatus.ApproveOnboard)">
            <div class="card !bg-cyan-600 text-surface-0 dark:text-surface-900 flex justify-between pt-6 h-full">
                <div class="overview-info">
                    <div class="m-0 mb-1 text-surface-0 dark:text-surface-900 text-lg font-semibold">Onboard Product</div>
                    <div class="m-0 text-surface-0 dark:text-surface-900 text-4xl font-semibold">{{ dashboardStore.data()?.onboardProduct }}</div>
                </div>
                <i class="pi pi-database !text-3xl"></i>
            </div>
        </div>
        <div class="flex-1 min-w-[10rem] cursor-pointer transform transition duration-300 hover:scale-105" (click)="navigateTo('/lead/follow-up', leadActivityStatus.Registration)">
            <div class="card !bg-green-600 text-white flex justify-between pt-6 h-full">
                <div class="overview-info">
                    <div class="m-0 mb-1 text-white font-semibold text-lg">Total Sold</div>
                    <div class="m-0 text-white text-4xl font-semibold">{{ dashboardStore.data()?.sold }}</div>
                </div>
                <i class="pi pi-cart-plus !text-3xl"></i>
            </div>
        </div>
    `,
    host: {
        class: 'flex flex-wrap gap-8'
    }
})
export class ProductWidget {
    dashboardStore = inject(DashboardStore);
    menuStore = inject(MenuStore);

    router = inject(Router);

    leadActivityStatus = LeadActivityStatus;
    productOnboardStatus = ProductOnboardStatus;

    permissionEnum = PermissionEnum;
    contentKeyEnum = ContentKeyEnum;

    navigateTo(route: string, status: any = {}) {
        this.router.navigate([route], { queryParams: { status } });
    }
}
