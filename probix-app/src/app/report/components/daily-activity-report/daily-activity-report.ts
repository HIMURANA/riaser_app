import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReportService, FollowUpReportData, DataEntryReportData } from '../../services/report.service';
import { GlobalFilterComponent } from '@/shared/components/global-filter/global-filter';

// PrimeNG Modules
import { TableModule } from 'primeng/table';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TabsModule } from 'primeng/tabs';

@Component({
    selector: 'app-daily-activity-report',
    standalone: true,
    imports: [CommonModule, GlobalFilterComponent, TableModule, TabsModule, CardModule, TagModule, ButtonModule, ProgressSpinnerModule],
    templateUrl: './daily-activity-report.html',
    styleUrl: './daily-activity-report.scss'
})
export class DailyActivityReport implements OnInit {
    activeTabIndex: number = 0;
    isLoading: boolean = false;

    // Filter Payload
    currentFilter: any = {};
    isDateGrouped: boolean = false;

    // Data Arrays
    productFollowUpData: FollowUpReportData[] = [];
    leadFollowUpData: FollowUpReportData[] = [];
    productEntryData: DataEntryReportData[] = [];
    leadEntryData: DataEntryReportData[] = [];

    constructor(private reportService: ReportService) {}

    ngOnInit(): void {
        // Initial fetch happens after filter applies, or we can fetch without filters initially.
        this.fetchDataForActiveTab();
    }

    onFilterApply(filterPayload: any) {
        this.currentFilter = filterPayload;
        if (filterPayload && filterPayload.userId) {
            this.isDateGrouped = true;
        } else {
            this.isDateGrouped = false;
        }
        this.fetchDataForActiveTab();
    }

    get filterAllowedRoles(): string[] {
        switch (this.activeTabIndex) {
            case 0:
                return ['product'];
            case 1:
                return ['sale'];
            case 2:
                return ['dc', 'product']; // Assuming Product/DC users enter property
            case 3:
                return ['collector', 'sale']; // Assuming Sales/Collector end users enter leads
            default:
                return ['sale', 'product', 'collector', 'dc'];
        }
    }

    onTabChange(value: string | number) {
        this.activeTabIndex = parseInt(value.toString(), 10);

        // We update the filter slightly whenever the tab changes to trigger
        // a re-fetch since the roles changed and the old user selection might be invalid.
        setTimeout(() => {
            this.fetchDataForActiveTab();
        }, 50);
    }

    fetchDataForActiveTab() {
        this.isLoading = true;

        switch (this.activeTabIndex) {
            case 0: // Product Follow-up
                this.reportService.getProductFollowUpReport(this.currentFilter).subscribe({
                    next: (res) => {
                        this.productFollowUpData = res;
                        this.isLoading = false;
                    },
                    error: (err) => {
                        console.error(err);
                        this.isLoading = false;
                    }
                });
                break;
            case 1: // Lead Follow-up
                this.reportService.getLeadFollowUpReport(this.currentFilter).subscribe({
                    next: (res) => {
                        this.leadFollowUpData = res;
                        this.isLoading = false;
                    },
                    error: (err) => {
                        console.error(err);
                        this.isLoading = false;
                    }
                });
                break;
            case 2: // Property Entry (DC)
                this.reportService.getDataEntryReport(this.currentFilter).subscribe({
                    next: (res) => {
                        this.productEntryData = res;
                        this.isLoading = false;
                    },
                    error: (err) => {
                        console.error(err);
                        this.isLoading = false;
                    }
                });
                break;
            case 3: // Lead Entry (Data Collector)
                this.reportService.getLeadEntryReport(this.currentFilter).subscribe({
                    next: (res) => {
                        this.leadEntryData = res;
                        this.isLoading = false;
                    },
                    error: (err) => {
                        console.error(err);
                        this.isLoading = false;
                    }
                });
                break;
        }
    }

    calculateTotal(data: any[], field: string): number {
        if (!data) return 0;
        let total = 0;
        for (let item of data) {
            if (item[field]) {
                total += item[field];
            }
        }
        return total;
    }
}
