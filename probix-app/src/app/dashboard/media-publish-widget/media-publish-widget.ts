import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SkeletonModule } from 'primeng/skeleton';
import { TextareaModule } from 'primeng/textarea';
import { TooltipModule } from 'primeng/tooltip';
import { Observable } from 'rxjs';

import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MediaPublishItem, MediaPublishService, MediaPublishStatus, PUBLISH_PLATFORMS, publishKind } from '@/media/services/media-publish.service';
import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';

/**
 * SEO dashboard panel: every finished photo / video edit (from a shoot request or from planned edit work on the media
 * calendar) and every finished design plan waits here until SEO marks where it was posted, or skips it when it needs no post.
 */
@Component({
    selector: 'app-media-publish-widget',
    imports: [CommonModule, FormsModule, RouterLink, ButtonModule, CheckboxModule, DialogModule, InputTextModule, SkeletonModule, TextareaModule, TooltipModule],
    template: `
        <div class="card !mb-0 flex flex-col gap-4">
            <div class="flex items-start justify-between gap-2">
                <div>
                    <h2 class="m-0 text-lg font-semibold">Posts to publish</h2>
                    <p class="m-0 text-xs text-muted-color">Edited photos and videos to post on Facebook, YouTube and other channels</p>
                </div>
                <p-button icon="pi pi-refresh" size="small" severity="secondary" [text]="true" [rounded]="true" ariaLabel="Refresh" pTooltip="Refresh" (onClick)="load()" />
            </div>

            <div class="flex flex-wrap gap-2" role="tablist" aria-label="Post status">
                @for (t of tabs; track t.status) {
                    <button
                        type="button"
                        role="tab"
                        class="px-3 py-1.5 rounded-full border text-sm cursor-pointer flex items-center gap-2"
                        [attr.aria-selected]="tab() === t.status"
                        [ngClass]="tab() === t.status ? 'bg-primary text-primary-contrast border-primary' : 'bg-transparent border-surface-300 dark:border-surface-600'"
                        (click)="setTab(t.status)"
                    >
                        {{ t.label }}
                        <span class="text-xs font-semibold px-1.5 rounded-full" [ngClass]="tab() === t.status ? 'bg-white/25' : 'bg-surface-200 dark:bg-surface-700'">{{ count(t.status) }}</span>
                    </button>
                }
            </div>

            @if (loading()) {
                <p-skeleton height="6rem" />
            } @else if (failed()) {
                <div class="text-sm text-muted-color">Could not load. <a class="cursor-pointer text-primary" (click)="load()">Try again</a></div>
            } @else if (items().length === 0) {
                <div class="text-sm text-muted-color text-center py-4"><i class="pi pi-check-circle text-emerald-500 mr-1"></i>{{ emptyText() }}</div>
            } @else {
                <ul class="list-none m-0 p-0 flex flex-col">
                    @for (item of items(); track item.id) {
                        <li class="flex flex-col sm:flex-row sm:items-center gap-3 py-3 border-t border-surface-200 dark:border-surface-700">
                            <span class="flex items-center justify-center w-10 h-10 rounded-lg shrink-0" [ngClass]="kindOf(item.kind).tone">
                                <i class="pi" [ngClass]="kindOf(item.kind).icon"></i>
                            </span>

                            <div class="min-w-0 flex-1">
                                <div class="text-sm font-medium break-words">{{ item.title }}</div>
                                <div class="text-xs text-muted-color flex flex-wrap gap-x-3 gap-y-1 mt-0.5">
                                    <span>{{ kindOf(item.kind).label }} · {{ item.workItemId ? 'Planned work' : 'Shoot request' }}</span>
                                    @if (item.productLabel) {
                                        <span class="break-words"><i class="pi pi-home text-[10px] mr-1"></i>{{ item.productLabel }}</span>
                                    }
                                    @if (item.editorName) {
                                        <span><i class="pi pi-user text-[10px] mr-1"></i>{{ item.editorName }}</span>
                                    }
                                    <span><i class="pi pi-clock text-[10px] mr-1"></i>Edited {{ item.editedAt | date: 'd MMM, h:mm a' }}</span>
                                </div>
                                <div class="text-xs flex flex-wrap gap-x-3 gap-y-1 mt-1">
                                    @if (item.outputLink) {
                                        <a class="text-primary underline" [href]="item.outputLink" target="_blank" rel="noopener noreferrer">{{ item.workItemId ? 'Open Drive link' : 'Open edited file' }}</a>
                                    }
                                    @if (item.requestId) {
                                        <a class="text-primary underline" [routerLink]="['/media/requests']" [queryParams]="{ id: item.requestId }">Open request</a>
                                    }
                                </div>
                                @if (item.editorNote) {
                                    <div class="text-xs mt-1 break-words whitespace-pre-line"><span class="text-muted-color">Remark: </span>{{ item.editorNote }}</div>
                                }

                                @if (item.status !== pending) {
                                    <div class="text-xs mt-1.5 flex flex-wrap items-center gap-x-2 gap-y-1">
                                        @if (item.status === posted) {
                                            @for (p of postedOn(item); track p.value) {
                                                @if (item.postLinks[p.value]) {
                                                    <a class="px-2 py-0.5 rounded-full bg-emerald-100 text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-300 no-underline" [href]="item.postLinks[p.value]" target="_blank" rel="noopener noreferrer">
                                                        <i [class]="p.icon + ' text-[10px] mr-1'"></i>{{ p.label }} <i class="pi pi-external-link text-[9px] ml-0.5"></i>
                                                    </a>
                                                } @else {
                                                    <span class="px-2 py-0.5 rounded-full bg-emerald-100 text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-300"><i [class]="p.icon + ' text-[10px] mr-1'"></i>{{ p.label }}</span>
                                                }
                                            }
                                        } @else {
                                            <span class="px-2 py-0.5 rounded-full bg-surface-200 dark:bg-surface-700">Skipped</span>
                                        }
                                        @if (item.note) {
                                            <span class="text-muted-color break-words">{{ item.note }}</span>
                                        }
                                        <span class="text-muted-color">{{ item.handlerName }} · {{ item.handledAt | date: 'd MMM, h:mm a' }}</span>
                                    </div>
                                }
                            </div>

                            @if (canWrite) {
                                <div class="flex gap-2 shrink-0">
                                    @if (item.status === pending) {
                                        <p-button label="Mark posted" icon="pi pi-check" size="small" (onClick)="openPost(item)" />
                                        <p-button label="Skip" icon="pi pi-forward" size="small" severity="secondary" [outlined]="true" (onClick)="openSkip(item)" />
                                    } @else {
                                        @if (item.status === posted) {
                                            <p-button label="Edit" icon="pi pi-pencil" size="small" severity="secondary" [outlined]="true" (onClick)="openPost(item)" />
                                        }
                                        <p-button label="Reopen" icon="pi pi-undo" size="small" severity="secondary" [text]="true" [loading]="busyId() === item.id" (onClick)="reopen(item)" />
                                    }
                                </div>
                            }
                        </li>
                    }
                </ul>
            }
        </div>

        <!-- Mark posted -->
        <p-dialog [(visible)]="postVisible" [modal]="true" [draggable]="false" [style]="{ width: '34rem' }" [breakpoints]="{ '640px': '95vw' }" header="Where was it posted?">
            @if (current(); as item) {
                <p class="m-0 mb-3 text-sm text-muted-color break-words">{{ item.title }} · {{ kindOf(item.kind).label }}</p>
                <div class="flex flex-col gap-3">
                    @for (p of platforms; track p.value) {
                        <div>
                            <div class="flex items-center gap-2">
                                <p-checkbox [inputId]="'pf' + p.value" [binary]="true" [ngModel]="isTicked(p.value)" (ngModelChange)="tick(p.value, $event)" />
                                <label [for]="'pf' + p.value" class="cursor-pointer text-sm"><i [class]="p.icon + ' mr-1'"></i>{{ p.label }}</label>
                            </div>
                            @if (isTicked(p.value)) {
                                <input pInputText type="url" class="w-full mt-2" [attr.aria-label]="p.label + ' post link'" placeholder="Post link (optional)" maxlength="500" [ngModel]="links()[p.value] || ''" (ngModelChange)="setLink(p.value, $event)" />
                            }
                        </div>
                    }
                    <div>
                        <label for="postNote" class="text-sm">Note <span class="text-muted-color">(optional)</span></label>
                        <textarea pTextarea id="postNote" class="w-full mt-1" rows="2" maxlength="500" [(ngModel)]="note"></textarea>
                    </div>
                </div>
            }
            <ng-template #footer>
                <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="postVisible = false" />
                <p-button label="Save" icon="pi pi-check" [loading]="saving()" [disabled]="ticked() === 0" (onClick)="savePosted()" />
            </ng-template>
        </p-dialog>

        <!-- Skip -->
        <p-dialog [(visible)]="skipVisible" [modal]="true" [draggable]="false" [style]="{ width: '30rem' }" [breakpoints]="{ '640px': '95vw' }" header="Skip this post?">
            @if (current(); as item) {
                <p class="m-0 mb-3 text-sm text-muted-color break-words">{{ item.title }} · {{ kindOf(item.kind).label }}</p>
                <label for="skipReason" class="text-sm">Why does it need no post? <span class="text-red-500">*</span></label>
                <textarea pTextarea id="skipReason" class="w-full mt-1" rows="3" maxlength="500" [(ngModel)]="reason" placeholder="e.g. Internal use only"></textarea>
            }
            <ng-template #footer>
                <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="skipVisible = false" />
                <p-button label="Skip post" icon="pi pi-forward" severity="secondary" [loading]="saving()" [disabled]="!reason.trim()" (onClick)="saveSkip()" />
            </ng-template>
        </p-dialog>
    `
})
export class MediaPublishWidget implements OnInit, OnDestroy {
    private service = inject(MediaPublishService);
    private messages = inject(MessageService);
    private menuStore = inject(MenuStore);

    readonly kindOf = publishKind;
    readonly pending = MediaPublishStatus.Pending;
    readonly posted = MediaPublishStatus.Posted;
    readonly platforms = PUBLISH_PLATFORMS;
    readonly tabs = [
        { status: MediaPublishStatus.Pending, label: 'To post' },
        { status: MediaPublishStatus.Posted, label: 'Posted' },
        { status: MediaPublishStatus.Skipped, label: 'Skipped' }
    ];
    readonly canWrite = this.menuStore.hasPermission(ContentKeyEnum.AdCampaign, PermissionEnum.Write);

    tab = signal<MediaPublishStatus>(MediaPublishStatus.Pending);
    loading = signal(true);
    failed = signal(false);
    items = signal<MediaPublishItem[]>([]);
    counts = signal({ pending: 0, posted: 0, skipped: 0 });
    emptyText = computed(() => (this.tab() === MediaPublishStatus.Pending ? 'Nothing waiting to be posted.' : this.tab() === MediaPublishStatus.Posted ? 'Nothing posted yet.' : 'Nothing skipped.'));

    // dialogs
    current = signal<MediaPublishItem | null>(null);
    postVisible = false;
    skipVisible = false;
    ticked = signal(0);
    links = signal<Record<number, string>>({});
    note = '';
    reason = '';
    saving = signal(false);
    busyId = signal<number | null>(null);

    private refresh = setInterval(() => this.load(true), 5 * 60000);

    ngOnInit(): void {
        this.load();
    }

    ngOnDestroy(): void {
        clearInterval(this.refresh);
    }

    count(status: MediaPublishStatus): number {
        const c = this.counts();
        return status === MediaPublishStatus.Pending ? c.pending : status === MediaPublishStatus.Posted ? c.posted : c.skipped;
    }

    setTab(status: MediaPublishStatus) {
        if (this.tab() === status) return;
        this.tab.set(status);
        this.load();
    }

    load(quiet = false) {
        if (!quiet) this.loading.set(true);
        this.failed.set(false);
        this.service.list(this.tab()).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.counts.set(res.data.counts);
                    this.items.set(res.data.items);
                } else this.failed.set(true);
                this.loading.set(false);
            },
            error: () => {
                this.failed.set(true);
                this.loading.set(false);
            }
        });
    }

    postedOn(item: MediaPublishItem) {
        return this.platforms.filter((p) => (item.platforms & p.value) !== 0);
    }

    // ── Mark posted ──
    openPost(item: MediaPublishItem) {
        this.current.set(item);
        this.ticked.set(item.platforms || 0);
        this.links.set(Object.fromEntries(Object.entries(item.postLinks ?? {}).map(([k, v]) => [Number(k), v])));
        this.note = item.status === MediaPublishStatus.Posted ? (item.note ?? '') : '';
        this.postVisible = true;
    }

    isTicked(value: number): boolean {
        return (this.ticked() & value) !== 0;
    }

    tick(value: number, on: boolean) {
        this.ticked.update((t) => (on ? t | value : t & ~value));
    }

    setLink(value: number, url: string) {
        this.links.update((l) => ({ ...l, [value]: url }));
    }

    savePosted() {
        const item = this.current();
        if (!item || this.ticked() === 0 || this.saving()) return;
        const links: Record<string, string> = {};
        for (const p of this.platforms) {
            const url = (this.links()[p.value] ?? '').trim();
            if (!this.isTicked(p.value) || !url) continue;
            if (!/^https?:\/\/\S+$/i.test(url)) {
                this.messages.add({ severity: 'warn', summary: 'Check the link', detail: `The ${p.label} link must start with http:// or https://` });
                return;
            }
            links[p.value] = url;
        }
        this.run(this.service.markPosted(item.id, this.ticked(), links, this.note.trim() || null), 'Marked as posted', () => (this.postVisible = false));
    }

    // ── Skip ──
    openSkip(item: MediaPublishItem) {
        this.current.set(item);
        this.reason = '';
        this.skipVisible = true;
    }

    saveSkip() {
        const item = this.current();
        if (!item || !this.reason.trim() || this.saving()) return;
        this.run(this.service.skip(item.id, this.reason.trim()), 'Post skipped', () => (this.skipVisible = false));
    }

    reopen(item: MediaPublishItem) {
        if (this.busyId()) return;
        this.busyId.set(item.id);
        this.run(this.service.reopen(item.id), 'Moved back to "To post"', () => this.busyId.set(null), () => this.busyId.set(null));
    }

    private run(call: Observable<ApiResponse<{ id: number }>>, done: string, onDone: () => void, onFail: () => void = () => {}) {
        this.saving.set(true);
        call.subscribe({
            next: (res) => {
                this.saving.set(false);
                if (res.success) {
                    this.messages.add({ severity: 'success', summary: 'Saved', detail: done });
                    onDone();
                    this.load(true);
                } else {
                    onFail();
                    this.messages.add({ severity: 'error', summary: 'Error', detail: res.message || 'Action failed.' });
                }
            },
            error: (err) => {
                this.saving.set(false);
                onFail();
                this.messages.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'Something went wrong.' });
            }
        });
    }
}
