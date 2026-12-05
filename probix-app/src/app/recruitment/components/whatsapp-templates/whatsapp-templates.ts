import { CommonModule } from '@angular/common';
import { Clipboard } from '@angular/cdk/clipboard';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { WhatsAppTemplate, WhatsAppTemplateInfo, numberedBody, templateStatusSeverity } from '../../models/hiring.model';
import { HiringService } from '../../services/hiring.service';

type StatusFilter = 'all' | 'ready' | 'attention';

interface Segment {
    text: string;
    variable: boolean;
}

/** Where each template is used, in plain words, so HR knows what they are approving. */
const USAGE: Record<string, { when: string; icon: string }> = {
    hr_interview_invitation: { when: "Sent from a candidate's page when you invite them to a test or interview.", icon: 'pi pi-calendar-plus' },
    hr_interview_reminder: { when: "Sent from a candidate's page as a reminder before a scheduled step.", icon: 'pi pi-bell' },
    hr_application_update: { when: "Sent from a candidate's page to tell them they are moving forward.", icon: 'pi pi-arrow-circle-right' },
    hr_application_regret: { when: "Sent from a candidate's page when they are not selected.", icon: 'pi pi-times-circle' },
    hr_offer_letter: { when: 'Sent automatically with a download link when you send an offer letter by WhatsApp.', icon: 'pi pi-file-edit' },
    hr_appointment_letter: { when: 'Sent automatically with a download link when you send an appointment letter by WhatsApp.', icon: 'pi pi-verified' }
};

const STATUS_TEXT: Record<string, string> = {
    APPROVED: 'Approved',
    PENDING: 'In review',
    REJECTED: 'Rejected',
    PAUSED: 'Paused',
    NOT_SUBMITTED: 'Not submitted'
};

/** The WhatsApp templates recruitment sends, with their approval status on Meta. */
@Component({
    selector: 'app-whatsapp-templates',
    imports: [CommonModule, ButtonModule, SkeletonModule, TagModule, ToastModule],
    providers: [MessageService],
    templateUrl: './whatsapp-templates.html'
})
export class WhatsappTemplates implements OnInit {
    private service = inject(HiringService);
    private messageService = inject(MessageService);
    private menuStore = inject(MenuStore);
    private clipboard = inject(Clipboard);

    statusSeverity = templateStatusSeverity;
    numberedBody = numberedBody;

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.WhatsappTemplates, PermissionEnum.Write));

    info = signal<WhatsAppTemplateInfo | null>(null);
    loading = signal(true);
    busy = signal(false);
    error = signal<string | null>(null);
    filter = signal<StatusFilter>('all');

    templates = computed(() => this.info()?.templates ?? []);
    /** Status is only known when the business account id is configured. */
    statusKnown = computed(() => this.templates().some((t) => t.status !== null));
    missingCount = computed(() => this.templates().filter((t) => t.status === 'NOT_SUBMITTED').length);

    tiles = computed(() => {
        const all = this.templates();
        const known = this.statusKnown();
        const n = (pred: (t: WhatsAppTemplate) => boolean) => (known ? all.filter(pred).length : null);
        return [
            { key: 'all' as StatusFilter, label: 'Templates', hint: 'Used by recruitment', value: all.length as number | null, icon: 'pi pi-comments', tone: 'text-primary' },
            { key: 'ready' as StatusFilter, label: 'Approved', hint: 'Ready to send', value: n((t) => t.status === 'APPROVED'), icon: 'pi pi-check-circle', tone: 'text-green-600' },
            { key: 'attention' as StatusFilter, label: 'Needs attention', hint: 'Not submitted, in review or rejected', value: n((t) => t.status !== 'APPROVED'), icon: 'pi pi-exclamation-triangle', tone: 'text-amber-500' }
        ];
    });

    visible = computed(() => {
        const f = this.filter();
        const all = this.templates();
        if (f === 'all' || !this.statusKnown()) return all;
        return all.filter((t) => (f === 'ready' ? t.status === 'APPROVED' : t.status !== 'APPROVED'));
    });

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.error.set(null);
        this.service.getWhatsAppTemplateStatus().subscribe({
            next: (res) => {
                if (res.success && res.data) this.info.set(res.data);
                else this.error.set(res.message || 'Could not load the templates');
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(err?.error?.message || 'Could not load the templates');
                this.loading.set(false);
            }
        });
    }

    submit() {
        this.busy.set(true);
        this.service.submitWhatsAppTemplates().subscribe({
            next: (res) => {
                this.busy.set(false);
                if (res.data) this.info.set(res.data);
                const failed = (res.results ?? []).filter((r) => !r.ok);
                if (failed.length) this.toast('error', failed.map((f) => `${f.name || 'Error'}: ${f.message}`).join(' | '));
                else this.toast('success', 'Submitted. Meta usually reviews utility templates within minutes to a day.');
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'Could not submit the templates');
            }
        });
    }

    usage(t: WhatsAppTemplate) {
        return USAGE[t.name] ?? { when: 'Used by the recruitment module.', icon: 'pi pi-comment' };
    }

    statusText(status: string | null): string {
        return status ? (STATUS_TEXT[status] ?? status) : 'Status unknown';
    }

    /** Splits the body so the {{variables}} can be highlighted in the preview. */
    segments(t: WhatsAppTemplate): Segment[] {
        const parts: Segment[] = [];
        const re = /{{\s*(\w+)\s*}}/g;
        let last = 0;
        let m: RegExpExecArray | null;
        while ((m = re.exec(t.body)) !== null) {
            if (m.index > last) parts.push({ text: t.body.slice(last, m.index), variable: false });
            parts.push({ text: m[1].replace(/_/g, ' '), variable: true });
            last = m.index + m[0].length;
        }
        if (last < t.body.length) parts.push({ text: t.body.slice(last), variable: false });
        return parts;
    }

    variableMap(t: WhatsAppTemplate): { n: number; token: string; name: string }[] {
        return t.variables.map((v, i) => ({ n: i + 1, token: '{{' + (i + 1) + '}}', name: v.replace(/_/g, ' ') }));
    }

    copy(text: string, what: string) {
        const ok = this.clipboard.copy(text);
        this.toast(ok ? 'success' : 'error', ok ? `${what} copied` : 'Copy failed');
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 7000 });
    }
}
