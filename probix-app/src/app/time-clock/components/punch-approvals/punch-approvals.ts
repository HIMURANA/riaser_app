import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { EManualPunchRequestType, ManualPunchRequest } from '@/time-clock/models/time-clock.model';

@Component({
    selector: 'app-punch-approvals',
    standalone: true,
    imports: [CommonModule, ButtonModule, CardModule, TableModule, TagModule, ToastModule],
    providers: [MessageService],
    templateUrl: './punch-approvals.html',
    styleUrl: './punch-approvals.scss'
})
export class PunchApprovalsComponent implements OnInit {
    private timeClockService = inject(TimeClockService);
    private messageService = inject(MessageService);

    requests: ManualPunchRequest[] = [];
    loading: boolean = true;
    EManualPunchRequestType = EManualPunchRequestType;

    ngOnInit(): void {
        this.loadRequests();
    }

    loadRequests() {
        this.loading = true;
        this.timeClockService.getAllPendingRequests().subscribe({
            next: (res) => {
                if (res.success) {
                    this.requests = res.data;
                }
                this.loading = false;
            },
            error: (err) => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Could not load requests' });
                this.loading = false;
            }
        });
    }

    approve(id: number) {
        this.timeClockService.approveRequest(id).subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Approved', detail: 'Request approved successfully' });
                    this.loadRequests();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Approval failed' });
                }
            },
            error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Approval failed' })
        });
    }

    reject(id: number) {
        this.timeClockService.rejectRequest(id).subscribe({
            next: (res: any) => {
                if (res.success) {
                    this.messageService.add({ severity: 'info', summary: 'Rejected', detail: 'Request rejected' });
                    this.loadRequests();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Rejection failed' });
                }
            },
            error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Rejection failed' })
        });
    }

    getTypeName(type: EManualPunchRequestType): string {
        switch (type) {
            case EManualPunchRequestType.PreClockIn:
                return 'On the way';
            case EManualPunchRequestType.ClockIn:
                return 'Clock In';
            case EManualPunchRequestType.ClockOut:
                return 'Clock Out';
            case EManualPunchRequestType.BreakIn:
                return 'Break Start';
            case EManualPunchRequestType.BreakOut:
                return 'Break End';
            default:
                return 'Unknown';
        }
    }

    mapsLink(lat: number, lng: number): string {
        return `https://www.google.com/maps?q=${lat},${lng}`;
    }

    getTypeSeverity(type: EManualPunchRequestType): any {
        switch (type) {
            case EManualPunchRequestType.PreClockIn:
                return 'info';
            case EManualPunchRequestType.ClockIn:
                return 'success';
            case EManualPunchRequestType.ClockOut:
                return 'warning';
            case EManualPunchRequestType.BreakIn:
                return 'secondary';
            case EManualPunchRequestType.BreakOut:
                return 'secondary';
            default:
                return 'info';
        }
    }
}
