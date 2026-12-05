// src/app/services/signalr.service.ts

import { ELocalStorageKeys } from '@/auth/services/auth.service';
import { environment } from '@/environments/environment';
import { AppNotification } from '@/shared/models/notification.model';
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import * as signalR from '@microsoft/signalr';
import { LocalStorageService } from 'ngx-webstorage';
import { BehaviorSubject } from 'rxjs';

const API_BASE = environment.apiBaseUrl;

@Injectable({
    providedIn: 'root'
})
export class SignalRService {
    private hubConnection!: signalR.HubConnection;

    // Emits when the server pushes an attendance update.
    // BehaviorSubject(null) ensures combineLatest never hangs on initial load.
    private attendanceState = new BehaviorSubject<any[] | null>(null);
    attendance$ = this.attendanceState.asObservable();

    private pendingRequestsState = new BehaviorSubject<any[] | null>(null);
    pendingRequests$ = this.pendingRequestsState.asObservable();

    private onLeaveRefreshState = new BehaviorSubject<boolean>(false);
    onLeaveRefresh$ = this.onLeaveRefreshState.asObservable();

    // Emitted once, live, the moment someone assigns responsibilities to the current user.
    private assignmentRequestState = new BehaviorSubject<any | null>(null);
    assignmentRequest$ = this.assignmentRequestState.asObservable();

    // Pushed on (re)connect with the full backlog of assignment requests awaiting this user's response.
    private assignmentPendingState = new BehaviorSubject<any[] | null>(null);
    assignmentPending$ = this.assignmentPendingState.asObservable();

    // Emitted to the original requester when their assigned colleague accepts/declines.
    private assignmentRespondedState = new BehaviorSubject<any | null>(null);
    assignmentResponded$ = this.assignmentRespondedState.asObservable();

    // Generic notification feed — new lead/product assignments, leave requested/approved/rejected, notices.
    private notificationState = new BehaviorSubject<AppNotification | null>(null);
    notification$ = this.notificationState.asObservable();

    // Connection state tracking
    public isConnected$ = new BehaviorSubject<boolean>(false);

    private demoTimer?: ReturnType<typeof setInterval>;

    constructor(
        private localStorageService: LocalStorageService,
        private http: HttpClient
    ) {
        this.buildConnection();
        this.registerEvents();
    }

    private buildConnection() {
        this.hubConnection = new signalR.HubConnectionBuilder()
            .withUrl(`${API_BASE}/timeclockhub`, {
                accessTokenFactory: () => this.localStorageService.retrieve(ELocalStorageKeys.AUTH_TOKEN)
            })
            .withAutomaticReconnect([0, 2000, 5000, 10000])
            .build();
    }

    startConnection() {
        // Demo sessions never open the hub (it broadcasts unmasked data); they poll a masked REST endpoint instead.
        if (environment.demo) {
            this.startDemoPolling();
            return;
        }

        if (this.hubConnection.state !== signalR.HubConnectionState.Disconnected) {
            console.log('SignalR is already connected or connecting.');
            return;
        }

        this.hubConnection
            .start()
            .then(() => {
                console.log('%cSignalR Connected', 'color: green');
                this.isConnected$.next(true);
            })
            .catch((err) => {
                console.error('SignalR failed to start', err);
                setTimeout(() => this.startConnection(), 3000); // retry
            });
    }

    private startDemoPolling() {
        if (this.demoTimer) return;

        const tick = () =>
            this.http.get<any>(`${API_BASE}/demo/live`).subscribe({
                next: (res) => {
                    if (!res?.success) return;
                    this.attendanceState.next(res.data?.timeSheet ?? []);
                    this.pendingRequestsState.next(res.data?.requests ?? []);
                    this.isConnected$.next(true);
                },
                error: () => {}
            });

        tick();
        this.demoTimer = setInterval(tick, 20000);
    }

    private registerEvents() {
        this.hubConnection.on('timeclockhub:update', (data) => {
            console.log('📩 New Message (Attendance):', data);
            this.attendanceState.next(data);
        });

        this.hubConnection.on('timeclockhub:requests', (data) => {
            console.log('📩 New Message (Requests):', data);
            this.pendingRequestsState.next(data);
        });

        this.hubConnection.on('leave:refresh', () => {
            console.log('📩 New Message (Leave Refresh)');
            this.onLeaveRefreshState.next(true);
        });

        this.hubConnection.on('leave:assignment-request', (data) => {
            console.log('📩 New Message (Assignment Request):', data);
            this.assignmentRequestState.next(data);
        });

        this.hubConnection.on('leave:assignment-pending', (data) => {
            console.log('📩 New Message (Pending Assignment Requests):', data);
            this.assignmentPendingState.next(data);
        });

        this.hubConnection.on('leave:assignment-responded', (data) => {
            console.log('📩 New Message (Assignment Responded):', data);
            this.assignmentRespondedState.next(data);
        });

        this.hubConnection.on('notification:new', (data: AppNotification) => {
            console.log('📩 New Message (Notification):', data);
            this.notificationState.next(data);
        });

        this.hubConnection.onreconnected(() => {
            console.log('%cSignalR Reconnected', 'color: orange');
            this.isConnected$.next(true);
        });

        this.hubConnection.onclose(() => {
            console.warn('SignalR connection closed.');
            this.isConnected$.next(false);
        });
    }

    // joinConversation(conversationId: number) {
    //   return this.hubConnection.invoke('JoinConversation', conversationId.toString());
    // }

    // sendMessage(conversationId: number, message: string) {
    //   return this.hubConnection.invoke('SendMessage', conversationId, message);
    // }
}
