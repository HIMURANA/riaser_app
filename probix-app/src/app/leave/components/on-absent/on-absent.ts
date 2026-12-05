import { CommonService } from '@/shared/services/common.service';
import { SignalRService } from '@/shared/services/signalr.service';
import { UsersStore } from '@/store/user/users.store';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { LeaveService } from '@/leave/services/leave.service';
import { CommonModule } from '@angular/common';
import { Component, effect, inject, OnInit } from '@angular/core';
import { catchError, combineLatest, map, Observable, of, startWith, switchMap } from 'rxjs';

@Component({
    selector: 'app-on-absent',
    imports: [CommonModule],
    templateUrl: './on-absent.html',
    styleUrl: './on-absent.scss'
})
export class OnAbsent implements OnInit {
    private usersStore = inject(UsersStore);
    private signalRService = inject(SignalRService);
    private timeClockService = inject(TimeClockService);
    private leaveService = inject(LeaveService);
    private commonService = inject(CommonService);

    users: any[] = this.usersStore.users();

    absentEmployees$!: Observable<any[] | null>;

    constructor() {
        this.usersStore.load();
        effect(() => {
            this.users = (this.usersStore.users() || []).filter((u: any) => u?.user?.isActive !== false);
        });
    }

    ngOnInit(): void {
        this.signalRService.startConnection();

        const leaves$ = this.signalRService.onLeaveRefresh$.pipe(
            startWith(true),
            switchMap(() => this.leaveService.getAllLeaves().pipe(catchError(() => of({ success: false, data: [] } as any)))),
            map((res: any) => (res?.success && Array.isArray(res.data) ? res.data : []))
        );

        this.absentEmployees$ = combineLatest([this.signalRService.attendance$, this.timeClockService.getTimeClockSettings(), leaves$]).pipe(
            map(([attendance, settings, leaves]) => {
                if (!settings?.success) return [];
                const { officeStartTime, lateGraceTime, offDay } = settings.data;
                return this.getAbsent(attendance ?? [], leaves, officeStartTime + lateGraceTime, offDay);
            })
        );
    }

    private getAbsent(attendance: any[], leaves: any[], allowedMinutes: number, offDay: number[]) {
        if (this.commonService.isOffDay(offDay)) return [];

        // Don't flag anyone until the grace period has passed.
        const now = new Date();
        if (now.getHours() * 60 + now.getMinutes() <= allowedMinutes) return [];

        const present = new Set<number>(attendance.map((r) => r.userId));

        const startOfDay = new Date();
        startOfDay.setHours(0, 0, 0, 0);
        const endOfDay = startOfDay.getTime() + 86_399_999;
        const onLeave = new Set<number>();
        leaves.forEach((l: any) => {
            if (l?.status !== 'Approved' && !l?.isApproved) return;
            if (l.start_date <= endOfDay && l.end_date >= startOfDay.getTime()) onLeave.add(l.userId ?? l.user_id);
        });

        return this.users
            .map((u) => u.user)
            .filter((p) => p && p.isActive !== false && !present.has(p.id) && !onLeave.has(p.id))
            .map((p) => ({
                userId: p.id,
                name: p.name || 'Employee',
                avatar: this.commonService.getAvatarUrl(p.imgUrl, p.name, { size: 48, background: 'random' })
            }));
    }
}
