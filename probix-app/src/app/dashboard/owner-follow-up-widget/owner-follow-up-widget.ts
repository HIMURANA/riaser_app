import { CommonModule } from '@angular/common';
import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';

import { FollowUpCounts, PropertySubmission } from '@/product/models/submission.model';
import { SubmissionService } from '@/product/services/submission.service';

/**
 * Dashboard card for the call center: how many owner call-backs are overdue / due today / never called,
 * and the most urgent few. Each row opens the Owner Follow-up panel on that submission.
 */
@Component({
    selector: 'app-owner-follow-up-widget',
    imports: [CommonModule, ButtonModule, SkeletonModule],
    template: `
        <div class="card !mb-0 flex flex-col gap-4">
            <div class="flex items-center justify-between gap-2">
                <div>
                    <h2 class="m-0 text-lg font-semibold">Owner follow-ups</h2>
                    <p class="m-0 text-xs text-muted-color">Owners who want to list a property</p>
                </div>
                <p-button label="Open panel" icon="pi pi-arrow-right" iconPos="right" size="small" severity="secondary" [outlined]="true" (onClick)="go()"></p-button>
            </div>

            @if (loading()) {
            <p-skeleton height="4rem"></p-skeleton>
            } @else if (failed()) {
            <div class="text-sm text-muted-color">Could not load. <a class="cursor-pointer text-primary" (click)="load()">Try again</a></div>
            } @else {
            <div class="grid grid-cols-3 gap-3 text-center">
                <button type="button" class="p-3 rounded-lg bg-surface-100 dark:bg-surface-800 border-0 cursor-pointer" (click)="go('overdue')">
                    <div class="text-2xl font-semibold" [class.text-red-500]="counts().overdue > 0">{{ counts().overdue }}</div>
                    <div class="text-xs text-muted-color">Overdue</div>
                </button>
                <button type="button" class="p-3 rounded-lg bg-surface-100 dark:bg-surface-800 border-0 cursor-pointer" (click)="go('today')">
                    <div class="text-2xl font-semibold">{{ counts().today }}</div>
                    <div class="text-xs text-muted-color">Due today</div>
                </button>
                <button type="button" class="p-3 rounded-lg bg-surface-100 dark:bg-surface-800 border-0 cursor-pointer" (click)="go('new')">
                    <div class="text-2xl font-semibold" [class.text-amber-500]="counts().new > 0">{{ counts().new }}</div>
                    <div class="text-xs text-muted-color">Never called</div>
                </button>
            </div>

            @if (urgent().length === 0) {
            <div class="text-sm text-muted-color text-center py-2"><i class="pi pi-check-circle text-emerald-500 mr-1"></i>No overdue calls.</div>
            } @else {
            <ul class="list-none m-0 p-0 flex flex-col">
                @for (s of urgent(); track s.id) {
                <li class="flex items-center justify-between gap-3 py-2 border-t border-surface-200 dark:border-surface-700 cursor-pointer" (click)="open(s)">
                    <div class="min-w-0">
                        <div class="text-sm font-medium truncate">{{ s.name }}</div>
                        <div class="text-xs text-muted-color font-mono">{{ s.phone }}</div>
                    </div>
                    <span class="text-xs text-red-500 whitespace-nowrap">{{ overdueBy(s) }}</span>
                </li>
                }
            </ul>
            }
            }
        </div>
    `
})
export class OwnerFollowUpWidget implements OnInit, OnDestroy {
    private service = inject(SubmissionService);
    private router = inject(Router);

    loading = signal(true);
    failed = signal(false);
    counts = signal<FollowUpCounts>({ new: 0, today: 0, overdue: 0, scheduled: 0, qualified: 0, open: 0 });
    urgent = signal<PropertySubmission[]>([]);

    private refresh = setInterval(() => this.load(true), 5 * 60000);

    ngOnInit(): void {
        this.load();
    }

    ngOnDestroy(): void {
        clearInterval(this.refresh);
    }

    load(quiet = false) {
        if (!quiet) this.loading.set(true);
        this.failed.set(false);
        this.service.followUps({ view: 'overdue', mine: true, page: 1, page_size: 5 }).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.counts.set(res.data.counts);
                    this.urgent.set(res.data.items);
                } else this.failed.set(true);
                this.loading.set(false);
            },
            error: () => {
                this.failed.set(true);
                this.loading.set(false);
            }
        });
    }

    overdueBy(s: PropertySubmission) {
        const mins = Math.max(1, Math.round((Date.now() - (s.next_action_at ?? Date.now())) / 60000));
        return mins < 60 ? `${mins} min late` : mins < 1440 ? `${Math.round(mins / 60)} h late` : `${Math.round(mins / 1440)} d late`;
    }

    go(view?: string) {
        this.router.navigate(['/product/submission-follow-up'], view ? { queryParams: { view } } : {});
    }

    open(s: PropertySubmission) {
        this.router.navigate(['/product/submission-follow-up'], { queryParams: { open: s.id } });
    }
}
