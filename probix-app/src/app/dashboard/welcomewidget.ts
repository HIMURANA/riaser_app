import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PopoverModule } from 'primeng/popover';
import { ButtonModule } from 'primeng/button';
import { ChartModule } from 'primeng/chart';
import { TooltipModule } from 'primeng/tooltip';
import { LayoutService } from '@/layout/service/layout.service';
import { debounceTime } from 'rxjs';
import { UserRoleStore } from '@/store/user/user-role.store';
import { AvatarModule } from 'primeng/avatar';
import { environment } from '@/environments/environment';

@Component({
    selector: 'welcome-widget',
    standalone: true,
    imports: [CommonModule, PopoverModule, ButtonModule, ChartModule, TooltipModule, AvatarModule],
    template: `
        <div class="flex flex-col sm:flex-row items-center gap-6">
            <div class="flex flex-col sm:flex-row items-center gap-4 pb-2">
                <div class="flex justify-center p-1">
                    <!-- Real uploaded avatar -->
                    <div style="width:56px;height:56px;border-radius:50%;overflow:hidden;border:3px solid var(--primary-color, #10b981);flex-shrink:0;">
                        <img [src]="avatarUrl" alt="Avatar" style="width:100%;height:100%;object-fit:cover;border-radius:50%;" />
                    </div>
                </div>
                <div class="flex flex-col items-center sm:items-start">
                    <span class="text-surface-800 dark:text-surface-50 text-2xl font-medium m-0 mb-1">Welcome {{ userRoleStore.user()?.name }}</span>
                    <h4 class="text-sm text-center font-semibold mb-2">{{ userRoleStore.roles()[0]?.role?.name }}@if (userRoleStore.roles()[0]?.branch?.name) {, {{ userRoleStore.roles()[0]?.branch?.name }}}</h4>
                </div>
            </div>
        </div>
    `
})
export class WelcomeWidget implements OnInit {
    layoutService = inject(LayoutService);
    userRoleStore = inject(UserRoleStore);

    get avatarUrl(): string {
        const u = this.userRoleStore.user();
        if (u?.imgUrl) {
            return u.imgUrl.startsWith('http') ? u.imgUrl : `${environment.apiBaseUrl.replace('/api', '')}/uploads/${u.imgUrl}`;
        }
        return `https://ui-avatars.com/api/?name=${encodeURIComponent(u?.name ?? 'U')}&background=10b981&color=fff&bold=true&size=64`;
    }

    usdChartData: any;

    btcChartData: any;

    poundChartData: any;

    chartOptions: any;

    subscription: any;

    constructor() {
        this.userRoleStore.load();
        this.subscription = this.layoutService.configUpdate$.pipe(debounceTime(50)).subscribe((config) => {
            this.initCharts();
        });
    }

    ngOnInit() {
        this.initCharts();
    }

    initCharts() {
        const documentStyle = getComputedStyle(document.documentElement);
        const textColor = documentStyle.getPropertyValue('--text-color');
        const textColorSecondary = documentStyle.getPropertyValue('--text-color-secondary');
        const surfaceBorder = documentStyle.getPropertyValue('--surface-border');

        //currency charts on top right
        this.usdChartData = {
            labels: ['January', 'February', 'March', 'April', 'May', 'June', 'July'],
            datasets: [
                {
                    label: 'Euro to US Dollar',
                    backgroundColor: documentStyle.getPropertyValue('--primary-light-color'),
                    borderColor: documentStyle.getPropertyValue('--primary-light-color'),
                    data: [1.1, 1.12, 1.15, 1.18, 1.2, 1.25, 1.3],
                    barThickness: 10
                }
            ]
        };

        this.btcChartData = {
            labels: ['January', 'February', 'March', 'April', 'May', 'June', 'July'],
            datasets: [
                {
                    label: 'Bitcoin to US Dollar',
                    backgroundColor: documentStyle.getPropertyValue('--primary-light-color'),
                    borderColor: documentStyle.getPropertyValue('--primary-light-color'),
                    data: [35000, 40000, 45000, 55000, 60000, 65000, 60000],
                    barThickness: 10
                }
            ]
        };

        this.poundChartData = {
            labels: ['January', 'February', 'March', 'April', 'May', 'June', 'July'],
            datasets: [
                {
                    label: 'GBP to US Dollar',
                    backgroundColor: documentStyle.getPropertyValue('--primary-light-color'),
                    borderColor: documentStyle.getPropertyValue('--primary-light-color'),
                    data: [1.3, 1.35, 1.4, 1.45, 1.5, 1.55, 1.6],
                    barThickness: 10
                }
            ]
        };

        //bar chart options
        this.chartOptions = {
            animation: {
                duration: 0
            },
            plugins: {
                legend: {
                    labels: {
                        color: textColor,
                        usePointStyle: true,
                        boxHeight: 15,
                        pointStyleWidth: 17,
                        padding: 14
                    }
                },
                tooltip: {
                    callbacks: {
                        label: function (context: any) {
                            let label = context.dataset.label || '';

                            if (label) {
                                label += ':';
                            }

                            if (context.parsed.y !== null) {
                                label += new Intl.NumberFormat('en-US', {
                                    style: 'currency',
                                    currency: 'USD'
                                }).format(context.parsed.y);
                            }
                            return label;
                        }
                    }
                }
            },
            scales: {
                x: {
                    ticks: {
                        color: textColorSecondary
                    },
                    grid: {
                        color: surfaceBorder
                    }
                },
                y: {
                    ticks: {
                        color: textColorSecondary
                    },
                    grid: {
                        color: surfaceBorder
                    }
                }
            }
        };
    }
}
