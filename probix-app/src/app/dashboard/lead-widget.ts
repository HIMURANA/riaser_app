import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DashboardStore } from '@/store/master/dashboard-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { Router } from '@angular/router';
import { LeadActivityStatus } from '@/lead-management/models/lead.model';

@Component({
    selector: 'lead-widget',
    standalone: true,
    imports: [CommonModule, FormsModule],
    template: `
        <div class="flex-1 min-w-[10rem] cursor-pointer transform transition duration-300 hover:scale-105" (click)="navigateTo(leadActivityStatus.All)">
            <div class="card !bg-teal-400 text-surface-0 dark:text-surface-900 flex justify-between pt-6 h-full">
                <div class="overview-info">
                    <div class="m-0 mb-1 text-surface-0 dark:text-surface-900 text-lg font-semibold">Active Lead</div>
                    <div class="m-0 text-surface-0 dark:text-surface-900 text-4xl font-semibold">{{ dashboardStore.data()?.activeLead }}</div>
                </div>
                <i class="pi pi-user-plus !text-3xl"></i>
            </div>
        </div>

        <div class="flex-1 min-w-[10rem] cursor-pointer transform transition duration-300 hover:scale-105" (click)="navigateTo(leadActivityStatus.Prospect)">
            <div class="card !bg-purple-400 text-white flex justify-between pt-6 h-full">
                <div class="overview-info">
                    <div class="m-0 mb-1 text-white text-lg font-semibold">Prospect</div>
                    <div class="m-0 text-white text-4xl font-semibold">{{ dashboardStore.data()?.prospectLead }}</div>
                </div>
                <i class="pi pi-ticket !text-3xl"></i>
            </div>
        </div>

        <div class="flex-1 min-w-[10rem] cursor-pointer transform transition duration-300 hover:scale-105" (click)="navigateTo(leadActivityStatus.HighProspect)">
            <div class="card !bg-rose-400 text-white flex justify-between pt-6 h-full">
                <div class="overview-info">
                    <div class="m-0 mb-1 text-white text-lg font-semibold">High Prospect</div>
                    <div class="m-0 text-white text-4xl font-semibold">{{ dashboardStore.data()?.highProspectLead }}</div>
                </div>
                <i class="pi pi-trophy !text-3xl"></i>
            </div>
        </div>
    `,
    host: {
        class: 'flex flex-wrap gap-8'
    }
})
export class LeadWidget {
    dashboardStore = inject(DashboardStore);
    menuStore = inject(MenuStore);

    router = inject(Router);

    leadActivityStatus = LeadActivityStatus;

    permissionEnum = PermissionEnum;
    contentKeyEnum = ContentKeyEnum;

    navigateTo(status: LeadActivityStatus) {
        this.router.navigate(['lead/follow-up'], { queryParams: { status } });
    }
}
