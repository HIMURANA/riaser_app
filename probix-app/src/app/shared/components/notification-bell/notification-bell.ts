import { CommonModule } from '@angular/common';
import { Component, computed, effect, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { LeaveRecord } from '@/leave/models/leave.model';
import { LeaveService } from '@/leave/services/leave.service';
import { LeaveEventService } from '@/leave/services/leave-event.service';
import { SignalRService } from '@/shared/services/signalr.service';
import { CommonService } from '@/shared/services/common.service';
import { NotificationService } from '@/shared/services/notification.service';
import { AppNotification, NotificationType } from '@/shared/models/notification.model';
import { UserRoleStore } from '@/store/user/user-role.store';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { PopoverModule, Popover } from 'primeng/popover';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { RippleModule } from 'primeng/ripple';
import { TooltipModule } from 'primeng/tooltip';
import { forkJoin, Subject, takeUntil } from 'rxjs';

const NOTIFICATION_ICON: Record<NotificationType, string> = {
    LeadAssigned: 'pi-user-plus',
    ProductAssigned: 'pi-home',
    LeaveRequested: 'pi-calendar-clock',
    LeaveApproved: 'pi-check-circle',
    LeaveRejected: 'pi-times-circle',
    Notice: 'pi-megaphone'
};

const NOTIFICATION_COLOR: Record<NotificationType, string> = {
    LeadAssigned: 'nf-blue',
    ProductAssigned: 'nf-purple',
    LeaveRequested: 'nf-amber',
    LeaveApproved: 'nf-green',
    LeaveRejected: 'nf-red',
    Notice: 'nf-indigo'
};

@Component({
    selector: 'app-notification-bell',
    standalone: true,
    imports: [CommonModule, FormsModule, ToastModule, PopoverModule, ButtonModule, TextareaModule, RippleModule, TooltipModule],
    providers: [MessageService],
    templateUrl: './notification-bell.html',
    styleUrl: './notification-bell.scss'
})
export class NotificationBell implements OnInit, OnDestroy {
    private leaveService = inject(LeaveService);
    private leaveEventService = inject(LeaveEventService);
    private signalRService = inject(SignalRService);
    private commonService = inject(CommonService);
    private notificationService = inject(NotificationService);
    private userRoleStore = inject(UserRoleStore);
    private messageService = inject(MessageService);
    private router = inject(Router);

    private destroy$ = new Subject<void>();

    // Requests where *I* am the assigned colleague and haven't responded yet.
    pendingReviews = signal<LeaveRecord[]>([]);
    // Row-level "submitting" + optional note state, keyed by leave id.
    submittingId = signal<number | null>(null);
    noteById = signal<Record<number, string>>({});
    expandedId = signal<number | null>(null);

    // Generic notification feed — lead/product assignments, leave requested/approved/rejected, notices.
    notifications = signal<AppNotification[]>([]);
    activeTab = signal<'action' | 'feed'>('action');

    unreadCount = computed(() => this.notifications().filter((n) => !n.isRead).length);
    count = computed(() => this.pendingReviews().length + this.unreadCount());

    private currentUserId = computed(() => this.userRoleStore.user()?.id ?? 0);
    private lastFetchedUserId = 0;

    constructor() {
        // The user store resolves asynchronously (localStorage / API round-trip), so a fixed
        // setTimeout guess would silently no-op if it fired first — this fetches the moment
        // the id actually becomes available, on every page the bell is mounted on.
        effect(() => {
            const uid = this.currentUserId();
            if (uid && uid !== this.lastFetchedUserId) {
                this.lastFetchedUserId = uid;
                this.loadAll(uid);
            }
        });
    }

    ngOnInit(): void {
        this.userRoleStore.load();
        this.signalRService.startConnection();

        // Backlog delivered right after the hub connection is (re)established.
        this.signalRService.assignmentPending$.pipe(takeUntil(this.destroy$)).subscribe((list) => {
            if (list) this.pendingReviews.set(list);
        });

        // A brand-new "assign responsibilities" request arriving live.
        this.signalRService.assignmentRequest$.pipe(takeUntil(this.destroy$)).subscribe((leave) => {
            if (!leave) return;
            this.pendingReviews.update((list) => (list.some((l) => l.id === leave.id) ? list : [leave, ...list]));

            const requesterName = leave.user?.name ?? 'A colleague';
            this.messageService.add({
                severity: 'info',
                summary: 'New responsibility request',
                detail: `${requesterName} wants you to cover their responsibilities while on leave. Check the bell to respond.`,
                life: 6000
            });
        });

        // The colleague I assigned has responded — let me know either way.
        this.signalRService.assignmentResponded$.pipe(takeUntil(this.destroy$)).subscribe((res) => {
            if (!res) return;
            this.messageService.add({
                severity: res.accepted ? 'success' : 'warn',
                summary: res.accepted ? 'Assignment accepted' : 'Assignment declined',
                detail: res.accepted
                    ? `${res.responderName ?? 'Your colleague'} accepted responsibility for your leave.`
                    : `${res.responderName ?? 'Your colleague'} declined to cover your responsibilities.`,
                life: 6000
            });
        });

        // A brand-new notification (lead/product assigned, leave requested/approved/rejected, notice) arriving live.
        this.signalRService.notification$.pipe(takeUntil(this.destroy$)).subscribe((n) => {
            if (!n) return;
            this.notifications.update((list) => (list.some((x) => x.id === n.id) ? list : [n, ...list]));
            this.messageService.add({
                severity: 'info',
                summary: n.title,
                detail: n.message,
                life: 6000
            });
        });
    }

    ngOnDestroy(): void {
        this.destroy$.next();
        this.destroy$.complete();
    }

    fetchPending() {
        const uid = this.currentUserId();
        if (!uid) return;
        this.leaveService.getPendingReviews(uid).subscribe({
            next: (res) => {
                if (res.success) this.pendingReviews.set(res.data ?? []);
            }
        });
    }

    fetchNotifications() {
        const uid = this.currentUserId();
        if (!uid) return;
        this.notificationService.getNotifications(uid, false, 30).subscribe({
            next: (res) => {
                if (res.success) this.notifications.set(res.data ?? []);
            }
        });
    }

    /** Loads both feeds together so the initial tab choice can look at the real combined result. */
    private loadAll(uid: number) {
        forkJoin({
            pending: this.leaveService.getPendingReviews(uid),
            notifications: this.notificationService.getNotifications(uid, false, 30)
        }).subscribe({
            next: ({ pending, notifications }) => {
                if (pending.success) this.pendingReviews.set(pending.data ?? []);
                if (notifications.success) this.notifications.set(notifications.data ?? []);

                // Default to whichever tab actually has something to show.
                if (this.pendingReviews().length === 0 && this.unreadCount() > 0) {
                    this.activeTab.set('feed');
                }
            }
        });
    }

    // ── Generic notification feed ─────────────────────────────
    setTab(tab: 'action' | 'feed') {
        this.activeTab.set(tab);
    }

    openNotification(n: AppNotification, popover?: Popover) {
        if (!n.isRead) {
            this.notifications.update((list) => list.map((x) => (x.id === n.id ? { ...x, isRead: true } : x)));
            this.notificationService.markAsRead(n.id).subscribe();
        }
        popover?.hide();
        if (n.link) this.router.navigateByUrl(n.link);
    }

    markAllNotificationsRead(event?: Event) {
        event?.stopPropagation();
        const uid = this.currentUserId();
        if (!uid || this.unreadCount() === 0) return;
        this.notificationService.markAllAsRead(uid).subscribe({
            next: (res) => {
                if (res.success) this.notifications.update((list) => list.map((x) => ({ ...x, isRead: true })));
            }
        });
    }

    notificationIcon(type: NotificationType): string {
        return NOTIFICATION_ICON[type] ?? 'pi-bell';
    }

    notificationColorClass(type: NotificationType): string {
        return NOTIFICATION_COLOR[type] ?? 'nf-blue';
    }

    timeAgo(ms: number | null | undefined): string {
        if (!ms) return '';
        const diffSec = Math.max(0, Math.floor((Date.now() - ms) / 1000));
        if (diffSec < 60) return 'Just now';
        const diffMin = Math.floor(diffSec / 60);
        if (diffMin < 60) return `${diffMin}m ago`;
        const diffHr = Math.floor(diffMin / 60);
        if (diffHr < 24) return `${diffHr}h ago`;
        const diffDay = Math.floor(diffHr / 24);
        if (diffDay < 7) return `${diffDay}d ago`;
        return new Date(ms).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' });
    }

    toggleExpand(leave: LeaveRecord) {
        this.expandedId.update((id) => (id === leave.id ? null : leave.id));
    }

    noteFor(leaveId: number): string {
        return this.noteById()[leaveId] ?? '';
    }

    onNoteChange(leaveId: number, value: string) {
        this.noteById.update((map) => ({ ...map, [leaveId]: value }));
    }

    respond(leave: LeaveRecord, accept: boolean, popover?: Popover, event?: Event) {
        event?.stopPropagation();
        this.submittingId.set(leave.id);
        const note = this.noteFor(leave.id) || undefined;
        const action$ = accept ? this.leaveService.acceptReview(leave.id, note) : this.leaveService.rejectReview(leave.id, note);

        action$.subscribe({
            next: (res) => {
                this.submittingId.set(null);
                if (res.success) {
                    this.pendingReviews.update((list) => list.filter((l) => l.id !== leave.id));
                    this.messageService.add({
                        severity: accept ? 'success' : 'info',
                        summary: accept ? 'Responsibility accepted' : 'Request declined',
                        detail: accept ? `You'll cover for ${leave.user?.name ?? 'your colleague'} while they're away.` : `You've declined ${leave.user?.name ?? 'your colleague'}'s request.`,
                        life: 4000
                    });
                    this.leaveEventService.emit({
                        event: accept ? 'assignment-accepted' : 'assignment-rejected',
                        leaveId: leave.id,
                        userId: leave.userId ?? leave.user_id
                    });
                    if (this.pendingReviews().length === 0) popover?.hide();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Action failed', detail: res.message ?? 'Could not submit your response.', life: 4000 });
                }
            },
            error: () => {
                this.submittingId.set(null);
                this.messageService.add({ severity: 'error', summary: 'Action failed', detail: 'Something went wrong. Please try again.', life: 4000 });
            }
        });
    }

    // ── Helpers ────────────────────────────────────────────────
    avatarUrl(leave: LeaveRecord): string {
        return this.commonService.getAvatarUrl(leave.user?.imgUrl, leave.user?.name, { size: 64, background: 'random' });
    }

    dateRange(leave: LeaveRecord): string {
        const fmt = (ms: number | null | undefined) => (ms ? new Date(ms).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' }) : null);
        const start = fmt(leave.start_date ?? leave.roaster_date);
        const end = leave.end_date && leave.end_date !== leave.start_date ? fmt(leave.end_date) : null;
        if (!start) return 'Date TBD';
        return end ? `${start} → ${end}` : start;
    }
}
