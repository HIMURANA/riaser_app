import { Component, effect, inject } from '@angular/core';
import { MessageWidget } from './messagewidget';
import { WelcomeWidget } from './welcomewidget';
import { ProductWidget } from './product-widget';
import { LeadFlowWidget } from './lead-flow-widget';
import { FollowUpWidget } from './follow-up-widget/follow-up-widget';
import { QuickActionsWidget } from './banking/quickactionswidget';
import { TransactionsWidget } from './banking/transactionswidget';
import { AllExpensesWidget } from './banking/allexpenseswidget';
import { UpgradeWidget } from './banking/upgradewidget';
import { LeadWidget } from './lead-widget';
import { DashboardStore } from '@/store/master/dashboard-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { isCrmDemo } from '@/environments/demo-brand';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { CommonModule } from '@angular/common';
import { SkeletonLoader } from '@/shared/components/skeleton-loader/skeleton-loader';
import { MessageModule } from 'primeng/message';
import { OnLeave } from '@/leave/components/on-leave/on-leave';
import { OnLate } from '@/leave/components/on-late/on-late';
import { OnAbsent } from '@/leave/components/on-absent/on-absent';
import { TimeClock } from '@/time-clock/components/time-clock/time-clock';
import { LeaveDashboard } from '@/leave/components/leave-dashboard/leave-dashboard';
import { ResignationDashboard } from '@/resignation/components/resignation-dashboard/resignation-dashboard';
import { AttendanceBreakdownWidget } from './attendance-breakdown-widget';
import { AttendanceSheetWidget } from './attendance-sheet-widget/attendance-sheet-widget';
import { NoticeBoardWidget } from './components/notice-board-widget/notice-board-widget';
import { UpcomingInterviewsWidget } from './upcoming-interviews-widget/upcoming-interviews-widget';

import { PunchApprovalsComponent } from '@/time-clock/components/punch-approvals/punch-approvals';
import { QueryFollowUpWidget } from './query-follow-up-widget/query-follow-up-widget';
import { OwnerFollowUpWidget } from './owner-follow-up-widget/owner-follow-up-widget';
import { MediaPublishWidget } from './media-publish-widget/media-publish-widget';

@Component({
    standalone: true,
    selector: 'dashboard',
    imports: [
        CommonModule,
        MessageModule,
        WelcomeWidget,
        NoticeBoardWidget,
        ProductWidget,
        LeadFlowWidget,
        FollowUpWidget,
        ProductWidget,
        LeadWidget,
        SkeletonLoader,
        OnLeave,
        OnLate,
        OnAbsent,
        TimeClock,
        LeaveDashboard,
        ResignationDashboard,
        AttendanceBreakdownWidget,
        AttendanceSheetWidget,
        UpcomingInterviewsWidget,
        QueryFollowUpWidget,
        OwnerFollowUpWidget,
        MediaPublishWidget
    ],
    template: `
        @if (dashboardStore.loading()) {
            <div class="card">
                <app-skeleton-loader />
            </div>
        } @else if (!dashboardStore.errorMessage() && dashboardStore?.data) {
            <div class="grid grid-cols-12 gap-y-8 md:gap-x-8 px-3 sm:px-6">
                <div class="col-span-12">
                    <welcome-widget />
                </div>

                @if (hasLeftColumnContent) {
                    <div [ngClass]="crmDemo ? 'col-span-12 min-w-0 flex flex-col gap-8' : 'col-span-12 xl:col-span-8 min-w-0 flex flex-col gap-8'">
                        @if (menuStore.hasPermission(contentKeyEnum.AttendanceSheet, permissionEnum.Write)) {
                            <!-- Attendance Sheet -->
                            <app-attendance-sheet-widget />

                            <!-- Recruitment: tests and interviews coming up (right after Daily Attendance) -->
                            @if (menuStore.hasPermission(contentKeyEnum.InterviewSchedule, permissionEnum.Read)) {
                                <app-upcoming-interviews-widget />
                            }

                            <!-- HR Leave Requests Widget -->
                            <!-- <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                    <app-on-leave></app-on-leave> -->
                            <app-leave-dashboard></app-leave-dashboard>
                            <!-- </div> -->
                        } @else if (menuStore.hasPermission(contentKeyEnum.InterviewSchedule, permissionEnum.Read)) {
                            <!-- Same widget for users who can't see Daily Attendance -->
                            <app-upcoming-interviews-widget />
                        }
                        @if (menuStore.hasPermission(contentKeyEnum.ResignationApproval, permissionEnum.Write)) {
                            <app-resignation-dashboard></app-resignation-dashboard>
                        }
                        @if (menuStore.hasPermission(contentKeyEnum.UpcomingLeadFollowUp, permissionEnum.Write) || menuStore.hasPermission(contentKeyEnum.UpcomingProductFollowUp, permissionEnum.Write)) {
                            <product-widget />
                            <lead-widget />
                            <div [ngClass]="followUpColumnClass">
                                @if (menuStore.hasPermission(contentKeyEnum.UpcomingLeadFollowUp, permissionEnum.Write)) {
                                    <follow-up-widget />
                                }
                                @if (menuStore.hasPermission(contentKeyEnum.UpcomingProductFollowUp, permissionEnum.Write)) {
                                    <follow-up-widget [isLeadFollowUp]="false" />
                                }
                            </div>
                        }
                        <!-- SEO: edited photos / videos waiting to be posted on social media -->
                        @if (menuStore.hasPermission(contentKeyEnum.AdCampaign, permissionEnum.Write)) {
                            <app-media-publish-widget />
                        }
                        @if (menuStore.hasPermission(contentKeyEnum.AdQueryReceive, permissionEnum.Write)) {
                            <app-query-follow-up-widget />
                        }
                        @if (menuStore.hasPermission(contentKeyEnum.SubmissionFollowUp, permissionEnum.Write)) {
                            <app-owner-follow-up-widget />
                        }
                        <!-- <lead-flow-widget /> -->
                    </div>
                }

                @if (!crmDemo) {
                    <div [ngClass]="hasLeftColumnContent ? 'col-span-12 xl:col-span-4 flex flex-col gap-8' : 'col-span-12 grid grid-cols-1 lg:grid-cols-2 gap-8'">
                        <app-notice-board-widget />
                        <app-time-clock />
                        <app-attendance-breakdown-widget />
                        <app-on-late />
                        <app-on-absent />
                        <app-on-leave></app-on-leave>
                        <!-- <all-expenses-widget /> -->
                    </div>
                }
            </div>
        } @else {
            <p-message severity="error">Server is not responding...</p-message>
        }
    `
})
export class Dashboard {
    dashboardStore = inject(DashboardStore);
    menuStore = inject(MenuStore);

    permissionEnum = PermissionEnum;
    contentKeyEnum = ContentKeyEnum;
    /** CRM demo build: no HR widgets (attendance, time clock, leave, notices). */
    crmDemo = isCrmDemo;

    get followUpColumnClass(): string {
        const hasLead = this.menuStore.hasPermission(this.contentKeyEnum.UpcomingLeadFollowUp, this.permissionEnum.Write);

        const hasProduct = this.menuStore.hasPermission(this.contentKeyEnum.UpcomingProductFollowUp, this.permissionEnum.Write);

        if (hasLead && hasProduct) return 'grid grid-cols-1 xl:grid-cols-2 gap-4 min-w-0';
        return 'grid grid-cols-1';
    }

    get hasLeftColumnContent(): boolean {
        const hasAttendance = this.menuStore.hasPermission(this.contentKeyEnum.AttendanceSheet, this.permissionEnum.Write);
        const hasLead = this.menuStore.hasPermission(this.contentKeyEnum.UpcomingLeadFollowUp, this.permissionEnum.Write);
        const hasProduct = this.menuStore.hasPermission(this.contentKeyEnum.UpcomingProductFollowUp, this.permissionEnum.Write);
        const hasInterviews = this.menuStore.hasPermission(this.contentKeyEnum.InterviewSchedule, this.permissionEnum.Read);
        const hasQueries = this.menuStore.hasPermission(this.contentKeyEnum.AdQueryReceive, this.permissionEnum.Write);
        const hasPosts = this.menuStore.hasPermission(this.contentKeyEnum.AdCampaign, this.permissionEnum.Write);
        return hasAttendance || hasLead || hasProduct || hasInterviews || hasQueries || hasPosts;
    }

    constructor() {
        effect(() => {
            this.dashboardStore.load();
        });
    }
}
