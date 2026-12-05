import { CommonService } from '@/shared/services/common.service';
import { SignalRService } from '@/shared/services/signalr.service';
import { ApiResponse } from '@/store/master/master.interface';
import { UsersStore } from '@/store/user/users.store';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { CommonModule } from '@angular/common';
import { Component, effect, inject, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { combineLatest, map, Observable } from 'rxjs';

@Component({
    selector: 'app-on-late',
    imports: [CommonModule, FormsModule, ButtonModule],
    templateUrl: './on-late.html',
    styleUrl: './on-late.scss'
})
export class OnLate implements OnInit {
    usersStore = inject(UsersStore);

    users = this.usersStore.users();

    lateEmployees$!: Observable<any[]>;

    constructor(
        private signalRService: SignalRService,
        private timeClockService: TimeClockService,
        private commonService: CommonService
    ) {
        this.usersStore.load();
        effect(() => {
            const users = this.usersStore.users();
            this.users = users.filter((user) => user.user?.isActive !== false);
        });
    }

    ngOnInit(): void {
        this.signalRService.startConnection();

        this.lateEmployees$ = combineLatest([this.signalRService.attendance$, this.timeClockService.getTimeClockSettings()]).pipe(
            map(([employees, settings]) => {
                if (settings.success) {
                    return this.getOnLates(employees ?? [], settings.data.officeStartTime, settings.data.lateGraceTime, settings.data.offDay);
                }

                return [];
            })
        );
    }

    getOnLates(data: any[], officeStartMinutes: number, graceMinutes: number, offDay: number[]) {
        console.log('offDay :', offDay);

        if (this.commonService.isOffDay(offDay)) {
            return [];
        }

        const allowedMinutes = officeStartMinutes + graceMinutes;

        const grouped = new Map<number, any>();

        data.forEach((record) => {
            const existing = grouped.get(record.userId);

            if (!existing || record.clockStartTime > existing.clockStartTime) {
                grouped.set(record.userId, record);
            }
        });

        return Array.from(grouped.values())
            .filter((user) => {
                const start = new Date(user.clockStartTime);
                const startMinutes = start.getHours() * 60 + start.getMinutes();

                return startMinutes > allowedMinutes; // only late users
            })
            .map((user) => {
                const profile = this.users.find((u) => u.user.id === user.userId)?.user;
                if (!profile || profile.isActive === false) {
                    return null;
                }

                return {
                    userId: user.userId,
                    clockStartTime: user.clockStartTime,
                    status: 'Late',
                    avatar: this.commonService.getAvatarUrl(profile?.imgUrl, profile?.name, {
                        size: 48,
                        background: 'random'
                    }),
                    name: profile?.name || 'Employee'
                };
            })
            .filter((item): item is NonNullable<typeof item> => item !== null);
    }
}
