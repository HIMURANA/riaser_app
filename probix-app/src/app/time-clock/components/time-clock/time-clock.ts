import { CommonModule } from '@angular/common';
import { Component, effect, OnDestroy, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DividerModule } from 'primeng/divider';
import { KnobModule } from 'primeng/knob';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { Subscription, timer } from 'rxjs';

import { CommonService } from '@/shared/services/common.service';
import { httpResource } from '@angular/common/http';
import { ApiResponse } from '@/store/master/master.interface';
import { environment } from '@/environments/environment';

import { SignalRService } from '@/shared/services/signalr.service';
import { MessageService } from 'primeng/api';
import { ITimeClockEvent } from '@/time-clock/models/time-clock-event.model';
import { ClockInRequestDto, ClockOutRequestDto, TimeClockResponse, EManualPunchRequestType, ManualPunchRequest } from '@/time-clock/models/time-clock.model';
import { TimeClockService } from '@/time-clock/time-clock.service';

const API_BASE = environment.apiBaseUrl;

@Component({
    selector: 'app-time-clock',
    imports: [CommonModule, CardModule, TagModule, FormsModule, KnobModule, ButtonModule, DividerModule, DialogModule],
    templateUrl: './time-clock.html',
    styleUrl: './time-clock.scss'
})
export class TimeClock implements OnInit, OnDestroy {
    apiUrl = (path: string) => `${API_BASE}/TimeClock/${path}`;

    currentDate = Date.now();
    private timer: any;

    isSubcribedTimer = false;

    durationSeconds = 0;

    clockInTimer = '00:00:00';
    isEmployee = true;
    isEmployeeRestricted = false;
    // timeClockSettings!: TimeClockSettings;

    isLoading = false;
    isClockIn = false;
    isPreClockIn = false;
    isBreakStart = false;
    requestIp: any = '';

    isBreakDialogOpen = false;
    breakNote = '';

    isPunchInDialogOpen = false;
    punchInNote = '';

    lastTimeClockEvent?: ITimeClockEvent;

    private subscriptionTimer: Subscription = new Subscription();
    private signalRSub: Subscription = new Subscription();

    timeClock = httpResource<ApiResponse<TimeClockResponse>>(() => {
        return this.apiUrl('');
    });

    pendingRequests = httpResource<ApiResponse<ManualPunchRequest[]>>(() => {
        return this.timeClockService.requestApiUrl('my-pending');
    });

    constructor(
        private commonService: CommonService,
        private messageService: MessageService,
        private timeClockService: TimeClockService,
        private signalRService: SignalRService
    ) {
        // Start timer when there is an active punch-in (no clock-out yet)
        effect(() => {
            const data = this.timeClock.value()?.data;
            if (data?.clockStartTime && !data?.clockEndTime) {
                this.startClockInTimer(new Date(data.clockStartTime));
            }
        });

        // Stop timer when auto punch-out is detected (reload returns no active session)
        effect(() => {
            const res = this.timeClock.value();
            if (!this.timeClock.isLoading() && res !== undefined) {
                // success=false means no active session → punch-out happened
                const hasActiveSession = res?.success && res?.data?.clockStartTime && !res?.data?.clockEndTime;
                if (!hasActiveSession) {
                    this.stopClockInTimer();
                }
            }
        });

        effect(() => {
            if (!this.pendingRequests.isLoading()) {
                this.isPreClockIn = false;
                this.isClockIn = false;
                this.isLoading = false;
            }
        });
    }

    get hasPendingPreClockIn() {
        return this.pendingRequests.value()?.data?.some((r: any) => r.requestType === 1);
    }

    get hasPendingClockIn() {
        return this.pendingRequests.value()?.data?.some((r: any) => r.requestType === 2);
    }

    get hasPendingClockOut() {
        return this.pendingRequests.value()?.data?.some((r: any) => r.requestType === 3);
    }

    get hasPendingBreakIn() {
        return this.pendingRequests.value()?.data?.some((r: any) => r.requestType === 4);
    }

    get hasPendingBreakOut() {
        return this.pendingRequests.value()?.data?.some((r: any) => r.requestType === 5);
    }

    get pendingRequestMessage(): string {
        if (this.hasPendingPreClockIn) return 'On the Way Request Pending Approval...';
        if (this.hasPendingClockIn) return 'Punch In Request Pending Approval...';
        if (this.hasPendingClockOut) return 'Punch Out Request Pending Approval...';
        if (this.hasPendingBreakIn) return 'Break Start Request Pending Approval...';
        if (this.hasPendingBreakOut) return 'Break End Request Pending Approval...';
        return '';
    }

    get isOnBreak(): boolean {
        const events = this.timeClock.value()?.data?.timeClockEvents;
        if (!events) return false;
        return events.some((e: any) => e.breakStartTime && !e.breakEndTime);
    }

    get breakStartTime(): number | null {
        const events = this.timeClock.value()?.data?.timeClockEvents;
        if (!events) return null;
        const breakEvent = events.find((e: any) => e.breakStartTime && !e.breakEndTime);
        return breakEvent ? breakEvent.breakStartTime || null : null;
    }

    ngOnInit(): void {
        this.timer = setInterval(() => {
            this.currentDate = Date.now();
        }, 1000); // update every second

        this.signalRService.startConnection();

        this.signalRSub.add(
            this.signalRService.attendance$.subscribe((data) => {
                if (data === null) return; // skip BehaviorSubject seed
                this.timeClock.reload();
            })
        );

        this.signalRSub.add(
            this.signalRService.pendingRequests$.subscribe((data) => {
                if (data === null) return; // skip BehaviorSubject seed
                this.pendingRequests.reload();
            })
        );
    }

    public startClockInTimer(clockStartTime: Date): void {
        if (!this.isSubcribedTimer) {
            this.isSubcribedTimer = true; // set before subscribe so guard is reliable
            this.subscriptionTimer = timer(0, 1000).subscribe(() => {
                this.clockInTimer = this.commonService.getTimeDifferenceFromCurrentTime(clockStartTime);
                this.durationSeconds = (this.currentDate - clockStartTime.getTime()) / 1000;
            });
        }
    }

    public stopClockInTimer(): void {
        if (this.isSubcribedTimer) {
            this.subscriptionTimer.unsubscribe();
            this.isSubcribedTimer = false;
            this.clockInTimer = '00:00:00';
        }
    }

    preClockIn(): void {
        this.isPreClockIn = true;

        this.timeClockService.submitPunchRequest({ requestType: EManualPunchRequestType.PreClockIn }).subscribe({
            next: (res: ApiResponse<any>) => {
                if (res.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Success',
                        detail: 'On the way request submitted for approval'
                    });

                    this.pendingRequests.reload();
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: res.data || 'Action failed'
                    });
                    this.isPreClockIn = false;
                }
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong'
                });

                this.isPreClockIn = false;
            }
        });
    }

    public openPunchInDialog(): void {
        this.punchInNote = '';
        this.isPunchInDialogOpen = true;
    }

    public punchIn(): void {
        this.isClockIn = true;

        navigator.geolocation.getCurrentPosition(
            (position) => {
                if (position) {
                    const payload = {
                        requestType: EManualPunchRequestType.ClockIn,
                        latitude: Number(position?.coords.latitude),
                        longitude: Number(position?.coords.longitude),
                        note: this.punchInNote || null
                    };

                    this.timeClockService.submitPunchRequest(payload).subscribe({
                        next: (res: ApiResponse<any>) => {
                            if (res.success) {
                                this.messageService.add({
                                    severity: 'success',
                                    summary: 'Success',
                                    detail: 'Clock In request submitted for approval'
                                });

                                this.pendingRequests.reload();
                                this.isPunchInDialogOpen = false;
                                // We no longer start timer immediately, wait for approval
                            } else {
                                this.messageService.add({
                                    severity: 'error',
                                    summary: 'Error',
                                    detail: res.data || 'Action failed'
                                });
                            }
                        },
                        error: (err) => {
                            this.messageService.add({
                                severity: 'error',
                                summary: 'Error',
                                detail: err.error?.message || 'Something went wrong'
                            });

                            this.isPreClockIn = false;
                        }
                    });
                } else {
                    this.messageService.add({
                        severity: 'warn',
                        summary: 'Error',
                        detail: 'Please turn on your location before Punch In'
                    });
                    this.isClockIn = false;
                }
            },
            (error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Something went wrong'
                });

                this.isClockIn = false;
            },
            { enableHighAccuracy: true }
        );
    }

    public punchOut(): void {
        this.isLoading = true;

        navigator.geolocation.getCurrentPosition(
            (position) => {
                if (position) {
                    const payload = {
                        requestType: EManualPunchRequestType.ClockOut,
                        latitude: Number(position?.coords.latitude),
                        longitude: Number(position?.coords.longitude)
                    };

                    this.timeClockService.submitPunchRequest(payload).subscribe({
                        next: (res: ApiResponse<any>) => {
                            if (res.success) {
                                this.messageService.add({
                                    severity: 'success',
                                    summary: 'Success',
                                    detail: 'Clock Out request submitted for approval'
                                });

                                this.pendingRequests.reload();
                            } else {
                                this.messageService.add({
                                    severity: 'error',
                                    summary: 'Error',
                                    detail: res.data || 'Action failed'
                                });
                                this.isLoading = false;
                            }
                        },
                        error: (err) => {
                            this.messageService.add({
                                severity: 'error',
                                summary: 'Error',
                                detail: err.error?.message || 'Something went wrong'
                            });

                            this.isLoading = false;
                        }
                    });
                } else {
                    this.messageService.add({
                        severity: 'warn',
                        summary: 'Error',
                        detail: 'Please turn on your location before Punch In'
                    });
                    this.isLoading = false;
                }
            },
            (error) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: error?.message || 'Something went wrong'
                });

                this.isLoading = false;
            },
            { enableHighAccuracy: true }
        );
    }

    public openBreakDialog(): void {
        this.breakNote = '';
        this.isBreakDialogOpen = true;
    }

    public breakIn(): void {
        this.isBreakStart = true;
        const payload = {
            requestType: EManualPunchRequestType.BreakIn,
            note: this.breakNote
        };

        this.timeClockService.submitPunchRequest(payload).subscribe({
            next: (res: ApiResponse<any>) => {
                if (res.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Success',
                        detail: 'Break request submitted for approval'
                    });
                    this.pendingRequests.reload();
                    this.isBreakDialogOpen = false;
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: res.data || 'Action failed'
                    });
                    this.isBreakStart = false;
                }
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong'
                });
                this.isBreakStart = false;
            }
        });
    }

    public breakOut(): void {
        this.isLoading = true;
        const payload = {
            requestType: EManualPunchRequestType.BreakOut
        };

        this.timeClockService.submitPunchRequest(payload).subscribe({
            next: (res: ApiResponse<any>) => {
                if (res.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Success',
                        detail: 'End Break request submitted for approval'
                    });
                    this.pendingRequests.reload();
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: res.data || 'Failed to end break'
                    });
                    this.isLoading = false;
                }
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong'
                });
                this.isLoading = false;
            }
        });
    }

    formatTime(seconds: number): string {
        const hrs = Math.floor(seconds / 3600);
        const mins = Math.floor((seconds % 3600) / 60);
        const secs = seconds % 60;

        return `${this.pad(hrs)}:${this.pad(mins)}:${this.pad(secs)}`;
    }

    pad(value: number): string {
        return value < 10 ? '0' + value : value.toString();
    }

    ngOnDestroy(): void {
        if (this.timer) {
            clearInterval(this.timer);
        }
        this.signalRSub.unsubscribe();
        this.subscriptionTimer.unsubscribe();
    }
}
