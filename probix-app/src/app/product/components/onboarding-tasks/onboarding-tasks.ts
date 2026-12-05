import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { PaginatorModule, PaginatorState } from 'primeng/paginator';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { Subject, debounceTime } from 'rxjs';

import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { OnboardingResult, OnboardingTask, OnboardingView, PropertySubmission, sourceLabel } from '../../models/submission.model';
import { SubmissionService } from '../../services/submission.service';
import { SubmissionDetail } from '../submission-detail/submission-detail';

/**
 * A product person's list of owners the call center confirmed. "Create property" opens the DC form with the owner's
 * details already filled in; saving it links the property back to the submission and moves it to "Done".
 */
@Component({
    selector: 'app-onboarding-tasks',
    imports: [CommonModule, FormsModule, ButtonModule, IconFieldModule, InputIconModule, InputTextModule, PaginatorModule, SkeletonModule, TagModule, ToastModule, BdtAmountPipe, SubmissionDetail],
    providers: [MessageService],
    templateUrl: './onboarding-tasks.html'
})
export class OnboardingTasks implements OnInit, OnDestroy {
    private service = inject(SubmissionService);
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private messages = inject(MessageService);

    sourceLabel = sourceLabel;
    view = signal<OnboardingView>('waiting');
    search = signal('');
    page = signal(1);
    pageSize = signal(20);

    items = signal<OnboardingTask[]>([]);
    total = signal(0);
    counts = signal<OnboardingResult['counts']>({ waiting: 0, done: 0, rejected: 0 });
    loading = signal(true);
    loadFailed = signal(false);
    openId = signal<number | null>(null);

    tabs = computed(() => {
        const c = this.counts();
        return [
            { key: 'waiting' as OnboardingView, label: 'To do', count: c.waiting, icon: 'pi pi-send', tone: 'text-amber-500' },
            { key: 'done' as OnboardingView, label: 'Added as property', count: c.done, icon: 'pi pi-check-circle', tone: 'text-emerald-500' },
            { key: 'rejected' as OnboardingView, label: 'Rejected', count: c.rejected, icon: 'pi pi-times-circle', tone: 'text-red-500' }
        ];
    });

    private search$ = new Subject<void>();
    private seq = 0;

    constructor() {
        this.search$.pipe(debounceTime(350)).subscribe(() => this.reload());
    }

    ngOnInit(): void {
        const open = Number(this.route.snapshot.queryParamMap.get('open'));
        if (open) this.openId.set(open);
        this.load();
    }

    ngOnDestroy(): void {
        this.search$.complete();
    }

    onSearch(v: string) {
        this.search.set(v);
        this.search$.next();
    }

    setView(v: OnboardingView) {
        this.view.set(v);
        this.reload();
    }

    reload() {
        this.page.set(1);
        this.load();
    }

    onPage(e: PaginatorState) {
        this.pageSize.set(e.rows ?? 20);
        this.page.set((e.page ?? 0) + 1);
        this.load();
    }

    load() {
        const seq = ++this.seq;
        this.loading.set(true);
        this.loadFailed.set(false);
        this.service.onboardingTasks({ view: this.view(), search: this.search(), page: this.page(), page_size: this.pageSize() }).subscribe({
            next: (res) => {
                if (seq !== this.seq) return;
                if (res.success && res.data) {
                    this.items.set(res.data.items);
                    this.total.set(res.data.total);
                    this.counts.set(res.data.counts);
                } else {
                    this.loadFailed.set(true);
                    this.toast(res.message || 'Could not load your onboarding tasks');
                }
                this.loading.set(false);
            },
            error: (err) => {
                if (seq !== this.seq) return;
                this.loadFailed.set(true);
                this.loading.set(false);
                this.toast(err?.status === 403 ? "You don't have permission to view onboarding tasks." : err?.error?.message || 'Could not load your onboarding tasks');
            }
        });
    }

    /** Opens the DC form prefilled from the submission; saving it performs the conversion. */
    createProperty(s: PropertySubmission) {
        this.router.navigate(['/product/data-collector/add'], { queryParams: { fromSubmission: s.id } });
    }

    openProperty(s: PropertySubmission) {
        if (s.converted_product_id) this.router.navigate(['/product/data-collector/edit', s.converted_product_id]);
    }

    open(s: PropertySubmission) {
        this.openId.set(s.id);
    }

    closeDrawer() {
        this.openId.set(null);
        if (this.route.snapshot.queryParamMap.has('open')) this.router.navigate([], { relativeTo: this.route, queryParams: { open: null }, queryParamsHandling: 'merge', replaceUrl: true });
    }

    tel(phone: string) {
        const d = (phone || '').replace(/\D/g, '');
        return d.startsWith('880') ? '+' + d : '+88' + d;
    }

    private toast(detail: string) {
        this.messages.add({ severity: 'error', summary: 'Error', detail });
    }
}
