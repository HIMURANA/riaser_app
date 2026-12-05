import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { WhatsAppConversation, WhatsAppMessage } from '@/lead-management/models/whatsapp-inbox.model';
import { WhatsAppInboxService } from '@/lead-management/services/whatsapp-inbox.service';
import { MenuStore } from '@/store/user/menu.store';
import { CommonModule } from '@angular/common';
import { Component, ElementRef, OnDestroy, computed, effect, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';

interface DayGroup {
    key: string;
    label: number;
    messages: WhatsAppMessage[];
}

/** WhatsApp Inbox: live customer chats (bot + staff replies) with a two-pane chat layout. */
@Component({
    selector: 'app-whatsapp-inbox',
    imports: [CommonModule, FormsModule, ButtonModule, IconFieldModule, InputIconModule, InputTextModule, MessageModule],
    templateUrl: './whatsapp-inbox.html'
})
export class WhatsAppInbox implements OnDestroy {
    private service = inject(WhatsAppInboxService);
    private menuStore = inject(MenuStore);

    private thread = viewChild<ElementRef<HTMLElement>>('thread');

    conversations = signal<WhatsAppConversation[]>([]);
    unreadTotal = computed(() => this.conversations().reduce((n, c) => n + c.unreadCount, 0));
    selectedId = signal<number | null>(null);
    selected = computed(() => this.conversations().find((c) => c.id === this.selectedId()) ?? null);

    messages = signal<WhatsAppMessage[]>([]);
    hasMore = signal(false);

    search = signal('');
    unreadOnly = signal(false);
    draft = signal('');

    loadingList = signal(false);
    loadingThread = signal(false);
    sending = signal(false);
    error = signal<string | null>(null);

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.WhatsAppInbox, PermissionEnum.Write));

    /** Messages grouped by calendar day for the date dividers. */
    days = computed<DayGroup[]>(() => {
        const groups: DayGroup[] = [];
        for (const m of this.messages()) {
            const d = new Date(m.sentAt);
            const key = `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`;
            const last = groups[groups.length - 1];
            if (last && last.key === key) last.messages.push(m);
            else groups.push({ key, label: m.sentAt, messages: [m] });
        }
        return groups;
    });

    private searchTimer?: ReturnType<typeof setTimeout>;
    private stickToBottom = true;

    constructor() {
        this.menuStore.load();
        this.loadConversations();

        this.service.connect();
        this.service.message$.pipe(takeUntilDestroyed()).subscribe(({ conversation, message }) => this.onLiveMessage(conversation, message));
        this.service.conversation$.pipe(takeUntilDestroyed()).subscribe((c) => this.upsertConversation(c));

        // keep the thread pinned to the newest message, unless the user scrolled up to read history
        effect(() => {
            this.messages();
            const el = this.thread()?.nativeElement;
            if (el && this.stickToBottom) queueMicrotask(() => (el.scrollTop = el.scrollHeight));
        });
    }

    ngOnDestroy() {
        clearTimeout(this.searchTimer);
        this.service.disconnect();
    }

    // ---------- list ----------

    loadConversations() {
        this.loadingList.set(true);
        this.service.conversations(this.search(), this.unreadOnly()).subscribe({
            next: (res) => {
                this.conversations.set(res.data);
                this.loadingList.set(false);
            },
            error: () => {
                this.error.set('Could not load conversations.');
                this.loadingList.set(false);
            }
        });
    }

    onSearch(value: string) {
        this.search.set(value);
        clearTimeout(this.searchTimer);
        this.searchTimer = setTimeout(() => this.loadConversations(), 300);
    }

    toggleUnread() {
        this.unreadOnly.update((v) => !v);
        this.loadConversations();
    }

    private upsertConversation(c: WhatsAppConversation) {
        this.conversations.update((list) => {
            const rest = list.filter((x) => x.id !== c.id);
            const existed = rest.length !== list.length;
            // flag-only updates keep their place; a new message moves the chat to the top
            if (existed) return list.map((x) => (x.id === c.id ? c : x));
            return [c, ...rest];
        });
    }

    private onLiveMessage(conversation: WhatsAppConversation, message: WhatsAppMessage) {
        const isOpen = this.selectedId() === conversation.id;
        // an open chat is being read right now: never show it as unread
        const next = isOpen ? { ...conversation, unreadCount: 0 } : conversation;
        this.conversations.update((list) => [next, ...list.filter((x) => x.id !== conversation.id)]);

        if (isOpen) {
            this.messages.update((list) => (list.some((m) => m.id === message.id) ? list : [...list, message]));
            if (message.sender === 'customer' && conversation.unreadCount > 0) this.service.markRead(conversation.id).subscribe();
        }
    }

    // ---------- thread ----------

    open(c: WhatsAppConversation) {
        this.selectedId.set(c.id);
        this.messages.set([]);
        this.hasMore.set(false);
        this.draft.set('');
        this.error.set(null);
        this.stickToBottom = true;
        this.loadingThread.set(true);

        this.service.messages(c.id).subscribe({
            next: (res) => {
                if (this.selectedId() !== c.id) return; // user already moved to another chat
                this.messages.set(res.data);
                this.hasMore.set(res.hasMore);
                this.upsertConversation({ ...res.conversation, unreadCount: 0 });
                this.loadingThread.set(false);
                if (c.unreadCount > 0) this.service.markRead(c.id).subscribe();
            },
            error: () => {
                this.error.set('Could not load messages.');
                this.loadingThread.set(false);
            }
        });
    }

    back() {
        this.selectedId.set(null);
    }

    loadEarlier() {
        const id = this.selectedId();
        const first = this.messages()[0];
        if (id == null || !first) return;
        const el = this.thread()?.nativeElement;
        const prevHeight = el?.scrollHeight ?? 0;
        this.stickToBottom = false;
        this.service.messages(id, first.sentAt).subscribe({
            next: (res) => {
                this.messages.update((list) => [...res.data, ...list]);
                this.hasMore.set(res.hasMore);
                // keep the viewport where it was after prepending
                queueMicrotask(() => {
                    if (el) el.scrollTop = el.scrollHeight - prevHeight;
                });
            },
            error: () => this.error.set('Could not load earlier messages.')
        });
    }

    onScroll(el: HTMLElement) {
        this.stickToBottom = el.scrollHeight - el.scrollTop - el.clientHeight < 80;
    }

    // ---------- actions ----------

    send() {
        const c = this.selected();
        const text = this.draft().trim();
        if (!c || !text || this.sending() || !this.canWrite()) return;

        this.sending.set(true);
        this.error.set(null);
        this.service.send(c.id, text).subscribe({
            next: (res) => {
                this.sending.set(false);
                if (res.data) {
                    this.stickToBottom = true;
                    const sent = res.data;
                    this.messages.update((list) => (list.some((m) => m.id === sent.id) ? list : [...list, sent]));
                }
                if (res.success) this.draft.set('');
                else this.error.set(res.message ?? 'Message was not sent.');
            },
            error: (err) => {
                this.sending.set(false);
                this.error.set(err?.error?.message ?? 'Message was not sent.');
            }
        });
    }

    onKey(e: KeyboardEvent) {
        if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
            e.preventDefault();
            this.send();
        }
    }

    toggleBot() {
        const c = this.selected();
        if (!c || !this.canWrite()) return;
        this.service.setBotPaused(c.id, !c.botPaused).subscribe({
            next: (res) => res.data && this.upsertConversation(res.data),
            error: () => this.error.set('Could not change the bot setting.')
        });
    }

    // ---------- display helpers ----------

    title(c: WhatsAppConversation): string {
        return c.profileName?.trim() || '+' + c.waId;
    }

    initial(c: WhatsAppConversation): string {
        const name = c.profileName?.trim();
        return name ? name.charAt(0).toUpperCase() : '#';
    }

    isToday(ts: number): boolean {
        return new Date(ts).toDateString() === new Date().toDateString();
    }

    senderLabel(m: WhatsAppMessage): string {
        return m.sender === 'bot' ? 'Bot' : m.sender === 'staff' ? 'Staff' : '';
    }
}
