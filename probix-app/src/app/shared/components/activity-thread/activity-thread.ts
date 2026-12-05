import { environment } from '@/environments/environment';
import { FollowUpCountdown } from '@/shared/components/follow-up-countdown/follow-up-countdown';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { AfterViewChecked, Component, ElementRef, ViewChild, computed, inject, input, output } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { ImageModule } from 'primeng/image';
import { TooltipModule } from 'primeng/tooltip';

/** One stage change or assignment of a lead, as shown in the thread (leads only). */
export interface ThreadStep {
    label: string;
    icon: string;
    color: string;
}

type PlanState = 'done' | 'missed' | 'upcoming';

export type ThreadMessage =
    | { kind: 'plan'; key: string; at: number; by: number; followUp: any; state: PlanState }
    | { kind: 'result'; key: string; at: number; by: number; followUp: any; auto: boolean }
    | { kind: 'event'; key: string; at: number; by: number; assignTo: number | null; title: string; icon: string; color: string; note: string | null };

const TYPE_LABEL: Record<string, string> = { '1': 'Call', '2': 'Meeting', '3': 'Visit', '4': 'Picture & video', '5': 'Other' };
const TYPE_ICON: Record<string, string> = { '1': 'pi-phone', '2': 'pi-users', '3': 'pi-map-marker', '4': 'pi-image', '5': 'pi-comment' };

/**
 * A lead's or property's follow-ups (and, for leads, its stage changes) as a chat: who planned what and when, what came of
 * it, and what is still open. Newest at the bottom; hover a time to see the full date. Used by the lead overview and the
 * property overview.
 */
@Component({
    selector: 'app-activity-thread',
    imports: [CommonModule, TooltipModule, ButtonModule, ImageModule, FollowUpCountdown],
    templateUrl: './activity-thread.html',
    styleUrl: './activity-thread.scss'
})
export class ActivityThread implements AfterViewChecked {
    private usersStore = inject(UsersStore);
    private userRoleStore = inject(UserRoleStore);

    /** Follow-up rows (lead_follow_up or product follow-ups). */
    followUps = input<any[]>([]);
    /** Lead activities (stage changes, assignments). Leave empty for properties. */
    activities = input<any[]>([]);
    /** Lookup of a stage number to its label / icon / colour. */
    steps = input<Record<number, ThreadStep>>({});
    /** May the reader finish open follow-ups? */
    canComplete = input(false);
    /** Reason the thread is read-only, shown in the footer. */
    lockedText = input<string>('');
    /** The note given when the lead was first assigned; stays pinned at the top while the conversation scrolls. */
    pinned = input<{ title: string; note: string; by?: number | null; at?: number | null } | null>(null);
    /** Height of the scrolling area. */
    height = input('52vh');

    complete = output<any>();

    @ViewChild('scroller') scroller?: ElementRef<HTMLElement>;
    private scrolledFor = -1;

    private now = Date.now();
    private me = computed(() => this.userRoleStore.user()?.id ?? 0);

    readonly mediaUrl = (path: string) => (!path || /^(https?:|blob:)/.test(path) ? path : `${environment.mediaUrl}/${path}`);

    messages = computed<ThreadMessage[]>(() => {
        const out: ThreadMessage[] = [];
        for (const f of this.followUps()) {
            const done = !!(f.isCompleted ?? f.is_completed);
            const planDate = f.followUpDate ?? f.follow_up_date;
            const state: PlanState = done ? 'done' : planDate < this.now ? 'missed' : 'upcoming';
            out.push({ kind: 'plan', key: `p${f.id}`, at: f.createdAt ?? planDate, by: f.createdBy, followUp: f, state });
            if (done) {
                const note = String(f.completedNote ?? '');
                out.push({
                    kind: 'result',
                    key: `r${f.id}`,
                    at: f.completedDate ?? f.updatedAt ?? planDate,
                    by: f.updatedBy ?? f.createdBy,
                    followUp: f,
                    auto: note === 'Lead reassigned' || note === 'Lead transferred'
                });
            }
        }
        for (const a of this.activities()) {
            const step = this.steps()[a.status] ?? { label: `Stage ${a.status}`, icon: 'pi pi-circle', color: '#94a3b8' };
            out.push({ kind: 'event', key: `a${a.id}`, at: a.createdAt, by: a.createdBy, assignTo: a.assignTo ?? null, title: step.label, icon: step.icon, color: step.color, note: a.remarks ?? null });
        }
        return out.sort((x, y) => x.at - y.at);
    });

    /** Open follow-ups, soonest first, for the summary above the chat. */
    open = computed(() =>
        this.followUps()
            .filter((f) => !(f.isCompleted ?? f.is_completed))
            .sort((a, b) => (a.followUpDate ?? 0) - (b.followUpDate ?? 0))
    );

    stats = computed(() => {
        const list = this.followUps();
        const done = list.filter((f) => f.isCompleted ?? f.is_completed).length;
        const missed = list.filter((f) => !(f.isCompleted ?? f.is_completed) && (f.followUpDate ?? 0) < this.now).length;
        return { total: list.length, done, missed, upcoming: list.length - done - missed };
    });

    ngAfterViewChecked(): void {
        // Open at the newest message, once per set of messages.
        const n = this.messages().length;
        const el = this.scroller?.nativeElement;
        if (el && n !== this.scrolledFor) {
            this.scrolledFor = n;
            el.scrollTop = el.scrollHeight;
        }
    }

    /** A note without the text "null" that older rows saved when it was left empty. */
    cleanNote(n: unknown): string {
        const t = String(n ?? '').trim();
        return t && !/^(null|undefined)$/i.test(t) ? t : '';
    }

    isMine(userId: number | null | undefined): boolean {
        return !!userId && userId === this.me();
    }

    name(id: number | null | undefined): string {
        if (!id) return 'System';
        return this.usersStore.users().find((u) => u.user?.id === id)?.user?.name ?? `User #${id}`;
    }

    initials(id: number | null | undefined): string {
        const n = id ? this.name(id) : 'S';
        const parts = n.trim().split(/\s+/).filter(Boolean);
        return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase() || '?';
    }

    typeLabel = (t: unknown) => TYPE_LABEL[String(t)] ?? 'Follow-up';
    typeIcon = (t: unknown) => TYPE_ICON[String(t)] ?? 'pi-comment';

    sameDay(a: number, b: number): boolean {
        return new Date(a).toDateString() === new Date(b).toDateString();
    }

    /** "Today", "Yesterday" or the date. */
    dayLabel(ms: number): string {
        const d = new Date(ms);
        const today = new Date();
        if (d.toDateString() === today.toDateString()) return 'Today';
        const y = new Date();
        y.setDate(y.getDate() - 1);
        if (d.toDateString() === y.toDateString()) return 'Yesterday';
        return d.toLocaleDateString('en-GB', { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' });
    }

    isImage(path: string): boolean {
        return /\.(jpg|jpeg|png|gif|webp)$/i.test((path ?? '').split('?')[0]);
    }

    /** How late a missed follow-up is, in words. */
    lateBy(plannedAt: number): string {
        const mins = Math.max(0, Math.round((this.now - plannedAt) / 60000));
        if (mins < 60) return `${mins} min late`;
        if (mins < 1440) return `${Math.round(mins / 60)} h late`;
        return `${Math.round(mins / 1440)} d late`;
    }
}

/** Lead stage numbers (LeadActivityStatus) as events in the thread. Shared by every window that shows a lead's conversation. */
export const LEAD_THREAD_STEPS: Record<number, ThreadStep> = {
    1: { label: 'Lead entered', icon: 'pi pi-inbox', color: '#64748b' },
    2: { label: 'Transferred', icon: 'pi pi-arrow-right-arrow-left', color: '#db2777' },
    3: { label: 'Assigned', icon: 'pi pi-user-plus', color: '#2563eb' },
    4: { label: 'KYC done', icon: 'pi pi-id-card', color: '#059669' },
    5: { label: 'Prospect', icon: 'pi pi-star', color: '#4f46e5' },
    6: { label: 'High prospect', icon: 'pi pi-bolt', color: '#d97706' },
    7: { label: 'Token received', icon: 'pi pi-file-plus', color: '#0891b2' },
    8: { label: 'Registered', icon: 'pi pi-verified', color: '#0d9488' },
    9: { label: 'On hold', icon: 'pi pi-pause', color: '#a16207' },
    10: { label: 'Junk', icon: 'pi pi-trash', color: '#dc2626' }
};

/** The first assignment note of a lead (what the sender wanted the seller to know), else the lead's own comment. */
export function firstAssignNote(activities: any[] | null | undefined, comment?: string | null): { title: string; note: string; by: number | null; at: number | null } | null {
    const first = [...(activities ?? [])].filter((a) => a.status === 3 && String(a.remarks ?? '').trim()).sort((a, b) => (a.createdAt ?? 0) - (b.createdAt ?? 0))[0];
    if (first) return { title: 'First assign note', note: String(first.remarks).trim(), by: first.createdBy ?? null, at: first.createdAt ?? null };
    const c = String(comment ?? '').trim();
    return c ? { title: 'Lead note', note: c, by: null, at: null } : null;
}
