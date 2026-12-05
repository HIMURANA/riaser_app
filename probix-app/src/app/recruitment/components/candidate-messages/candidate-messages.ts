import { CommonModule } from '@angular/common';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { Candidate, whatsappLink } from '../../models/candidate.model';
import {
    AUTO_TEMPLATE_VARIABLES,
    CandidateMessage,
    CandidateStep,
    MESSAGE_TEMPLATES,
    MessageChannel,
    WhatsAppTemplate,
    WhatsAppTemplateInfo,
    fillTemplate,
    messageStatusSeverity,
    renderWhatsAppBody,
    templateStatusSeverity
} from '../../models/hiring.model';
import { HiringService } from '../../services/hiring.service';

type WhatsAppMode = 'template' | 'manual';

/** Contact log for a candidate, and the composer for email / WhatsApp / call notes. */
@Component({
    selector: 'app-candidate-messages',
    imports: [CommonModule, FormsModule, ButtonModule, DialogModule, InputTextModule, SelectModule, SelectButtonModule, SkeletonModule, TagModule, TextareaModule, ToastModule],
    providers: [MessageService],
    templateUrl: './candidate-messages.html'
})
export class CandidateMessages implements OnInit {
    candidate = input.required<Candidate>();

    private service = inject(HiringService);
    private messageService = inject(MessageService);
    private menuStore = inject(MenuStore);
    private userRoleStore = inject(UserRoleStore);

    messageStatusSeverity = messageStatusSeverity;
    templateStatusSeverity = templateStatusSeverity;
    templates = MESSAGE_TEMPLATES;
    channelOptions: { label: string; value: MessageChannel; icon: string }[] = [
        { label: 'Email', value: 'Email', icon: 'pi pi-envelope' },
        { label: 'WhatsApp', value: 'WhatsApp', icon: 'pi pi-whatsapp' },
        { label: 'Call log', value: 'Call', icon: 'pi pi-phone' }
    ];
    waModeOptions: { label: string; value: WhatsAppMode }[] = [
        { label: 'Official template', value: 'template' },
        { label: 'Write my own', value: 'manual' }
    ];
    channelIcon: Record<MessageChannel, string> = { Email: 'pi pi-envelope', WhatsApp: 'pi pi-whatsapp', Call: 'pi pi-phone' };

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.HiringPipeline, PermissionEnum.Write));

    items = signal<CandidateMessage[]>([]);
    loading = signal(true);
    busy = signal(false);

    // composer
    open = false;
    channel: MessageChannel = 'Email';
    templateId: string | null = null;
    subject = '';
    body = '';
    step: CandidateStep | null = null;
    notConfigured = signal(false);

    // WhatsApp official templates
    waInfo = signal<WhatsAppTemplateInfo | null>(null);
    waMode = signal<WhatsAppMode>('template');
    waTemplateName = signal<string | null>(null);
    waValues = signal<Record<string, string>>({});

    waTemplate = computed<WhatsAppTemplate | null>(() => this.waInfo()?.templates.find((t) => t.name === this.waTemplateName()) ?? null);
    /** Variables the user fills in (candidate name and job title come from the candidate). */
    waEditableVars = computed(() => (this.waTemplate()?.variables ?? []).filter((v) => !AUTO_TEMPLATE_VARIABLES.includes(v)));
    waPreview = computed(() => {
        const t = this.waTemplate();
        if (!t) return '';
        return renderWhatsAppBody(t, { ...this.waValues(), candidate_name: this.candidate().name, job_title: this.candidate().job_circular_title ?? 'the position' });
    });
    /** Meta only delivers approved templates; warn early when we know it isn't. */
    waBlockedReason = computed(() => {
        const info = this.waInfo();
        const t = this.waTemplate();
        if (!info?.can_send) return 'WhatsApp Cloud API is not configured on the server.';
        if (!t) return null;
        if (t.status && t.status !== 'APPROVED') return t.status === 'NOT_SUBMITTED' ? 'This template has not been submitted to Meta yet.' : `This template is ${t.status.toLowerCase()} on Meta, so it can't be sent yet.`;
        return null;
    });

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.service.getMessages(this.candidate().id).subscribe({
            next: (res) => {
                this.items.set(res.success ? (res.data ?? []) : []);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    /** Opens the composer, optionally about a specific step (prefills date, venue and the invitation template). */
    openComposer(step?: CandidateStep | null, channel: MessageChannel = 'Email') {
        this.step = step ?? null;
        this.channel = channel === 'Email' && !this.candidate().email && this.candidate().phone ? 'WhatsApp' : channel;
        this.notConfigured.set(false);
        this.subject = '';
        this.body = '';
        this.templateId = null;
        if (this.channel !== 'Call') this.applyTemplate(this.step?.scheduled_at ? 'invite' : 'custom');
        this.loadWhatsAppTemplates();
        this.open = true;
    }

    onChannelChange(channel: MessageChannel) {
        this.channel = channel;
        this.notConfigured.set(false);
        if (channel === 'Call') {
            this.templateId = null;
            this.subject = '';
            this.body = '';
        } else if (!this.templateId) {
            this.applyTemplate(this.step?.scheduled_at ? 'invite' : 'custom');
        }
    }

    applyTemplate(id: string) {
        const t = this.templates.find((x) => x.id === id);
        if (!t) return;
        this.templateId = id;
        const { date, time } = this.stepWhen();
        const ctx = {
            candidate_name: this.candidate().name,
            job_title: this.candidate().job_circular_title ?? 'the position',
            step_name: this.step?.step_name,
            date,
            time,
            venue: this.step?.venue ?? undefined,
            sender_name: this.userRoleStore.user()?.name ?? undefined
        };
        this.subject = fillTemplate(t.subject, ctx);
        this.body = fillTemplate(t.body, ctx);
    }

    private stepWhen(): { date?: string; time?: string } {
        const at = this.step?.scheduled_at;
        if (!at) return {};
        const d = new Date(at);
        return {
            date: d.toLocaleDateString('en-GB', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' }),
            time: d.toLocaleTimeString('en-US', { hour: 'numeric', minute: '2-digit' })
        };
    }

    // ── WhatsApp official templates ──

    private loadWhatsAppTemplates() {
        this.service.getWhatsAppTemplates().subscribe({
            next: (res) => {
                const info = res.success && res.data ? res.data : null;
                this.waInfo.set(info);
                if (!info) return;
                this.waMode.set(info.can_send ? 'template' : 'manual');
                const preferred = this.step?.scheduled_at ? 'hr_interview_invitation' : 'hr_application_update';
                this.selectWaTemplate(info.templates.find((t) => t.name === preferred)?.name ?? info.templates[0]?.name ?? null);
            },
            error: () => this.waInfo.set(null)
        });
    }

    selectWaTemplate(name: string | null) {
        this.waTemplateName.set(name);
        const { date, time } = this.stepWhen();
        this.waValues.set({
            step_name: this.step?.step_name ?? '',
            date: date ?? '',
            time: time ?? '',
            venue: this.step?.venue ?? ''
        });
    }

    setWaValue(key: string, value: string) {
        this.waValues.update((v) => ({ ...v, [key]: value }));
    }

    label(key: string): string {
        const text = key.replace(/_/g, ' ');
        return text.charAt(0).toUpperCase() + text.slice(1);
    }

    // ── Actions ──

    sendEmail() {
        this.submit({ send: true });
    }

    openMailApp() {
        const c = this.candidate();
        if (!c.email) return;
        window.location.href = `mailto:${c.email}?subject=${encodeURIComponent(this.subject)}&body=${encodeURIComponent(this.body)}`;
        this.submit({ send: false });
    }

    /** Sends the approved template through the WhatsApp Cloud API. */
    sendWhatsAppTemplate() {
        const t = this.waTemplate();
        if (!t) return this.toast('error', 'Choose a template.');
        const missing = this.waEditableVars().filter((v) => !(this.waValues()[v] ?? '').trim());
        if (missing.length) return this.toast('error', `Fill in: ${missing.map((m) => m.replace(/_/g, ' ')).join(', ')}.`);

        this.busy.set(true);
        this.service.sendMessage(this.candidate().id, { channel: 'WhatsApp', candidate_step_id: this.step?.id ?? null, subject: null, body: '', send: true, whatsapp_template: t.name, variables: this.waValues() }).subscribe({
            next: (res) => this.afterSend(res, 'WhatsApp message sent'),
            error: (err) => this.afterSendError(err)
        });
    }

    /** Free text: opens WhatsApp (works if the candidate wrote to you in the last 24 hours) and records it. */
    openWhatsApp() {
        const link = whatsappLink(this.candidate().phone);
        if (!link) return this.toast('error', 'This candidate has no valid phone number.');
        window.open(`${link}?text=${encodeURIComponent(this.body)}`, '_blank', 'noopener');
        this.submit({ send: false });
    }

    logCall() {
        this.submit({ send: false });
    }

    private submit(opts: { send: boolean }) {
        if (!this.body.trim()) return this.toast('error', this.channel === 'Call' ? 'Add a note about the call.' : 'Write a message first.');
        if (this.channel === 'Email' && !this.subject.trim()) return this.toast('error', 'Add a subject.');

        this.busy.set(true);
        this.service
            .sendMessage(this.candidate().id, {
                channel: this.channel,
                candidate_step_id: this.step?.id ?? null,
                subject: this.channel === 'Email' ? this.subject.trim() : null,
                body: this.body.trim(),
                send: opts.send
            })
            .subscribe({
                next: (res) => this.afterSend(res, opts.send ? 'Email sent' : 'Recorded in the contact log'),
                error: (err) => this.afterSendError(err)
            });
    }

    private afterSend(res: { success: boolean; message?: string; not_configured?: boolean }, successText: string) {
        this.busy.set(false);
        if (res.success) {
            this.open = false;
            this.toast('success', successText);
            this.load();
        } else {
            if (res.not_configured) this.notConfigured.set(true);
            this.toast('error', res.message || 'Could not complete');
            this.load(); // a failed attempt is still logged
        }
    }

    private afterSendError(err: { error?: { message?: string } }) {
        this.busy.set(false);
        this.toast('error', err?.error?.message || 'Could not complete');
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 5000 });
    }
}
