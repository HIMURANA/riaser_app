import { CommonModule } from '@angular/common';
import { Clipboard } from '@angular/cdk/clipboard';
import { Component, computed, ElementRef, inject, OnDestroy, OnInit, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { IntakeLogItem, IntakeOutcome, IntakeStatus, outcomeSeverity } from '../../models/email-intake.model';
import { EmailIntakeService } from '../../services/email-intake.service';

type OutcomeFilter = 'all' | IntakeOutcome;

/** What each outcome means, in plain words. */
const OUTCOME_HELP: Record<IntakeOutcome, string> = {
    Imported: 'A new candidate was created from this email.',
    Duplicate: 'This person already applied for the same job, so nothing new was created.',
    Skipped: 'Ignored.',
    Failed: 'It quoted a job code but could not be turned into a candidate.'
};

/** The backend's technical reasons, rewritten for HR. */
const REASON_TEXT: Record<string, string> = {
    'no matching job circular': 'The job code in the subject does not match any job circular.',
    'automated sender': 'Automatic mail (no-reply, bounce or notification).',
    'reply from an existing candidate': 'A reply from someone already in your candidate list.',
    'no sender address': 'The email had no sender address.',
    'matched a job circular': 'Linked to the job circular named in the subject.'
};

/** Health of the mailbox intake, the result of the last check, and every application received by email. */
@Component({
    selector: 'app-email-intake',
    imports: [CommonModule, FormsModule, ButtonModule, ConfirmDialogModule, IconFieldModule, InputIconModule, InputTextModule, SkeletonModule, TagModule, ToastModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './email-intake.html'
})
export class EmailIntake implements OnInit, OnDestroy {
    private service = inject(EmailIntakeService);
    private router = inject(Router);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);
    private menuStore = inject(MenuStore);
    private clipboard = inject(Clipboard);

    outcomeSeverity = outcomeSeverity;
    outcomeHelp = OUTCOME_HELP;

    resultCard = viewChild<ElementRef<HTMLElement>>('resultCard');

    status = signal<IntakeStatus | null>(null);
    loading = signal(true);
    running = signal(false);
    clearing = signal(false);
    error = signal<string | null>(null);
    search = signal('');
    outcomeFilter = signal<OutcomeFilter>('all');
    private timer: ReturnType<typeof setInterval> | null = null;

    canRun = computed(() => this.menuStore.hasPermission(ContentKeyEnum.EmailIntake, PermissionEnum.Write));
    canClear = computed(() => this.menuStore.hasPermission(ContentKeyEnum.EmailIntake, PermissionEnum.Delete));

    /** One-line health summary shown at the top, with what to do about it. */
    health = computed<{ tone: 'ok' | 'warn' | 'bad' | 'off'; title: string; text: string; action: string | null } | null>(() => {
        const s = this.status();
        if (!s) return null;
        if (!s.configured)
            return {
                tone: 'bad',
                title: 'Mailbox login is not set',
                text: "The system doesn't know which mailbox to read yet.",
                action: 'Set the mailbox user and password (Smtp:User and Smtp:Password, or ImapIntake:User and ImapIntake:Password), restart the backend, then press Check mailbox now.'
            };
        if (s.last_error) return { tone: 'bad', title: 'The last check failed', text: s.last_error, action: 'Fix the problem above, then press Check mailbox now to try again.' };
        if (!s.enabled)
            return {
                tone: 'off',
                title: 'Automatic checking is off',
                text: 'Nothing is read until you switch it on. You can still test with Check mailbox now.',
                action: 'When the test works, set ImapIntake:Enabled to true and restart the backend.'
            };
        if (!s.last_success_at) return { tone: 'warn', title: 'Waiting for the first check', text: 'The mailbox is checked automatically every couple of minutes.', action: null };
        return { tone: 'ok', title: 'Connected and checking automatically', text: `Reading ${s.mailbox ?? 'the mailbox'} about every 2 minutes. Only emails that quote a job code are imported.`, action: null };
    });

    /** The result of the most recent check, written as a sentence a non-technical person can read. */
    lastCheck = computed(() => {
        const s = this.status();
        const r = s?.last_run;
        if (!s || !r || s.last_error) return null;

        const days = s.lookback_days;
        const period = days === 1 ? 'the last day' : `the last ${days} days`;
        const n = (count: number, one: string, many: string) => `${count} ${count === 1 ? one : many}`;

        let tone: 'good' | 'neutral' | 'bad' = 'neutral';
        let icon = 'pi pi-inbox';
        let title: string;
        let text: string;

        if (r.imported > 0) {
            tone = 'good';
            icon = 'pi pi-user-plus';
            title = `${n(r.imported, 'new candidate', 'new candidates')} imported`;
            text = `Found ${n(r.examined, 'email', 'emails')} with a job code among ${r.scanned} emails from ${period}.`;
        } else if (r.scanned === 0) {
            title = 'No emails found';
            text = `There is no mail in the mailbox from ${period}.`;
        } else if (r.examined === 0) {
            title = 'Nothing to import';
            text = `Looked through ${n(r.scanned, 'email', 'emails')} from ${period}. None had a job code in the subject, so none were treated as applications.`;
        } else if (r.duplicates > 0 && r.failed === 0) {
            icon = 'pi pi-clone';
            title = 'No new candidates';
            text = `${n(r.duplicates, 'application had', 'applications had')} already been received for that job, so nothing new was added.`;
        } else if (r.failed > 0) {
            tone = 'bad';
            icon = 'pi pi-exclamation-triangle';
            title = `${n(r.failed, 'email needs', 'emails need')} attention`;
            text = 'They quoted a job code but could not be turned into candidates. See the list below.';
        } else {
            title = 'Nothing new';
            text = `Everything that matched a job code was already handled. Looked at ${n(r.scanned, 'email', 'emails')} from ${period}.`;
        }

        return { tone, icon, title, text, r, at: s.last_run_at };
    });

    /** Emails the latest check handled — what it just did. */
    lastCheckItems = computed(() => (this.status()?.recent ?? []).filter((i) => i.in_last_check));

    counts = computed(() => {
        const recent = this.status()?.recent ?? [];
        const n = (o: IntakeOutcome) => recent.filter((r) => r.outcome === o).length;
        return { all: recent.length, Imported: n('Imported'), Failed: n('Failed') };
    });

    tiles = computed(() => {
        const c = this.counts();
        return [
            { key: 'all' as OutcomeFilter, label: 'All applications', hint: 'Matched a job circular', count: c.all, icon: 'pi pi-inbox', tone: 'text-primary' },
            { key: 'Imported' as OutcomeFilter, label: 'Imported', hint: 'New candidates', count: c.Imported, icon: 'pi pi-user-plus', tone: 'text-green-600' },
            { key: 'Failed' as OutcomeFilter, label: 'Failed', hint: 'Need a look', count: c.Failed, icon: 'pi pi-exclamation-triangle', tone: 'text-red-500' }
        ];
    });

    filtered = computed(() => {
        const term = this.search().trim().toLowerCase();
        const f = this.outcomeFilter();
        return (this.status()?.recent ?? []).filter((r) => {
            if (f !== 'all' && r.outcome !== f) return false;
            if (!term) return true;
            return [r.candidate_name, r.from_email, r.subject, r.job_circular_code].some((v) => (v ?? '').toLowerCase().includes(term));
        });
    });

    /** What applicants should write, so their CV is matched to the right job automatically. */
    exampleSubject = 'Application for Sales Executive [JC-2026-001]';

    ngOnInit(): void {
        this.load();
        this.timer = setInterval(() => this.load(true), 30_000);
    }

    ngOnDestroy(): void {
        if (this.timer) clearInterval(this.timer);
    }

    load(silent = false) {
        if (!silent) this.loading.set(true);
        this.service.getStatus().subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.status.set(res.data);
                    this.error.set(null);
                } else this.error.set(res.message || 'Could not load the status');
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(err?.error?.message || 'Could not load the status');
                this.loading.set(false);
            }
        });
    }

    runNow() {
        this.running.set(true);
        this.service.run().subscribe({
            next: (res) => {
                this.running.set(false);
                if (res.data) this.status.set(res.data);
                if (res.success) {
                    // Bring the result into view: that is what the user pressed the button to see.
                    setTimeout(() => this.resultCard()?.nativeElement.scrollIntoView({ behavior: 'smooth', block: 'start' }), 50);
                } else {
                    this.toast('error', res.message || 'The mailbox check failed');
                }
            },
            error: (err) => {
                this.running.set(false);
                this.toast('error', err?.error?.message || 'The mailbox check failed');
            }
        });
    }

    confirmClear() {
        this.confirmationService.confirm({
            header: 'Clear the history?',
            icon: 'pi pi-trash',
            message:
                'This empties the list on this page only. No candidates are deleted, and emails that were already imported will not be imported again. Emails still in your inbox from the last few days are simply looked at once more on the next check.',
            acceptLabel: 'Clear history',
            acceptButtonStyleClass: 'p-button-danger',
            rejectLabel: 'Cancel',
            rejectButtonStyleClass: 'p-button-text p-button-secondary',
            accept: () => {
                this.clearing.set(true);
                this.service.clearHistory().subscribe({
                    next: (res) => {
                        this.clearing.set(false);
                        if (res.success && res.data) {
                            this.status.set(res.data);
                            this.outcomeFilter.set('all');
                            this.toast('success', 'History cleared. Press "Check mailbox now" to look at your inbox again.');
                        } else this.toast('error', res.message || 'Could not clear the history');
                    },
                    error: (err) => {
                        this.clearing.set(false);
                        this.toast('error', err?.error?.message || 'Could not clear the history');
                    }
                });
            }
        });
    }

    friendly(item: IntakeLogItem): string | null {
        if (!item.detail) return null;
        if (item.detail.startsWith('Error:')) return 'Something went wrong while reading this email. ' + item.detail.replace(/^Error:\s*/, '');
        return REASON_TEXT[item.detail] ?? item.detail;
    }

    canOpen(item: IntakeLogItem): boolean {
        return !!item.candidate_id && item.outcome === 'Imported';
    }

    openCandidate(item: IntakeLogItem) {
        if (item.candidate_id) this.router.navigate(['/recruitment/candidates', item.candidate_id]);
    }

    goCandidates() {
        this.router.navigate(['/recruitment/candidates']);
    }

    clearFilters() {
        this.search.set('');
        this.outcomeFilter.set('all');
    }

    copy(text: string, what: string) {
        const ok = this.clipboard.copy(text);
        this.toast(ok ? 'success' : 'error', ok ? `${what} copied` : 'Copy failed');
    }

    /** "2 min ago" — easier to read than a clock time. */
    relative(ms: number): string {
        const mins = Math.round((Date.now() - ms) / 60_000);
        if (mins < 1) return 'just now';
        if (mins < 60) return `${mins} min ago`;
        const hours = Math.round(mins / 60);
        if (hours < 24) return `${hours} hour${hours === 1 ? '' : 's'} ago`;
        const days = Math.round(hours / 24);
        return `${days} day${days === 1 ? '' : 's'} ago`;
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 6000 });
    }
}
