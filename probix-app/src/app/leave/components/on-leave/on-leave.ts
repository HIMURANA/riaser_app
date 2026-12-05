import { CommonService } from '@/shared/services/common.service';
import { SignalRService } from '@/shared/services/signalr.service';
import { UsersStore } from '@/store/user/users.store';
import { LeaveService } from '@/leave/services/leave.service';
import { LeaveRecord } from '@/leave/models/leave.model';
import { CommonModule } from '@angular/common';
import { Component, effect, inject, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { Observable, startWith, switchMap, map, catchError, of } from 'rxjs';

@Component({
    selector: 'app-on-leave',
    imports: [CommonModule, FormsModule, ButtonModule],
    templateUrl: './on-leave.html',
    styleUrl: './on-leave.scss'
})
export class OnLeave implements OnInit {
    usersStore = inject(UsersStore);
    leaveService = inject(LeaveService);
    signalRService = inject(SignalRService);
    commonService = inject(CommonService);

    users = this.usersStore.users();

    onLeaveEmployees$!: Observable<any[]>;

    constructor() {
        this.usersStore.load();
        effect(() => {
            const users = this.usersStore.users();
            this.users = (users || []).filter((user: any) => user?.user?.isActive !== false);
        });
    }

    ngOnInit(): void {
        this.signalRService.startConnection();

        this.onLeaveEmployees$ = this.signalRService.onLeaveRefresh$.pipe(
            startWith(true),
            switchMap(() =>
                this.leaveService.getAllLeaves().pipe(
                    catchError((err) => {
                        console.error('Failed to load leaves', err);
                        return of({ success: false, data: [] });
                    })
                )
            ),
            map((response) => {
                if (response?.success && response?.data) {
                    return this.getEmployeesOnLeave(response.data);
                }
                return [];
            })
        );
    }

    getEmployeesOnLeave(leaves: LeaveRecord[]): any[] {
        if (!leaves || !Array.isArray(leaves)) {
            return [];
        }

        const today = new Date();
        today.setHours(0, 0, 0, 0);

        const endOfToday = new Date(today);
        endOfToday.setHours(23, 59, 59, 999);

        const todayMs = today.getTime();
        const endOfTodayMs = endOfToday.getTime();

        const grouped = new Map<number, any>();

        leaves.forEach((leave) => {
            if (!leave || (leave.status !== 'Approved' && !leave.isApproved)) return;
            if (!leave.start_date || !leave.end_date) return;

            if (leave.start_date <= endOfTodayMs && leave.end_date >= todayMs) {
                const userId = leave.userId || leave.user_id;
                if (userId === undefined) return;

                const profile = this.users?.find((u: any) => u?.user?.id === userId)?.user || leave.user;

                if (!profile || profile.isActive === false) return;

                if (!grouped.has(userId)) {
                    grouped.set(userId, {
                        userId: userId,
                        leaveTypeId: leave.leaveTypeId,
                        leaveTypeName: leave.leaveType?.name || 'Leave',
                        status: 'On Leave',
                        avatar: this.commonService.getAvatarUrl(profile?.imgUrl, profile?.name, {
                            size: 48,
                            background: 'random'
                        }),
                        name: profile?.name || 'Employee'
                    });
                }
            }
        });

        return Array.from(grouped.values());
    }
}
