import { Component, computed, Input, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { environment } from '@/environments/environment';
import { GuidePlace, PAGE_GUIDES, PageGuide } from '@/website-management/page-guides';

const STORAGE_KEY = 'pageGuideOpen';

/**
 * "How this works" panel at the top of a screen: where its content shows on the website and what Add, Edit and Delete do there.
 * The text comes from website-management/page-guides.ts (one entry per screen). Open / closed is remembered for all screens.
 */
@Component({
    selector: 'app-page-guide',
    imports: [CommonModule],
    template: `
        @if (guide(); as g) {
            <section class="mb-4 rounded-xl border border-sky-200 bg-sky-50/70 p-3 text-sm dark:border-sky-900 dark:bg-sky-950/20">
                <button type="button" class="flex w-full items-center justify-between gap-2 text-left font-semibold" (click)="toggle()" [attr.aria-expanded]="open()">
                    <span><i class="pi pi-info-circle mr-2 text-sky-600"></i>How this works</span>
                    <i class="pi" [ngClass]="open() ? 'pi-chevron-up' : 'pi-chevron-down'"></i>
                </button>
                <p class="mb-0 mt-2">{{ g.summary }}</p>
                @if (places().length) {
                    <p class="mb-0 mt-2 flex flex-wrap items-center gap-2">
                        <span class="text-muted-color">Shows on the website:</span>
                        @for (p of places(); track p.path + p.label) {
                            <a [href]="site(p.path)" target="_blank" rel="noopener" class="rounded-full border border-sky-300 bg-white px-3 py-0.5 no-underline hover:bg-sky-100 dark:bg-surface-900">{{ p.label }} <i class="pi pi-external-link text-xs"></i></a>
                        }
                    </p>
                } @else if (!g.appearsOn.length && noSite) {
                    <p class="mb-0 mt-2 text-muted-color">This screen is for your team only: visitors never see it.</p>
                }
                @if (open()) {
                    <div class="mt-3 grid grid-cols-1 gap-3 md:grid-cols-3">
                        <div class="rounded-lg bg-white p-3 dark:bg-surface-900"><p class="m-0 mb-1 font-semibold text-green-700"><i class="pi pi-plus-circle mr-1"></i>If you add</p><p class="m-0">{{ g.add }}</p></div>
                        <div class="rounded-lg bg-white p-3 dark:bg-surface-900"><p class="m-0 mb-1 font-semibold text-blue-700"><i class="pi pi-pencil mr-1"></i>If you edit</p><p class="m-0">{{ g.edit }}</p></div>
                        <div class="rounded-lg bg-white p-3 dark:bg-surface-900"><p class="m-0 mb-1 font-semibold text-red-700"><i class="pi pi-trash mr-1"></i>If you delete</p><p class="m-0">{{ g.delete }}</p></div>
                    </div>
                    @if (g.tips?.length) {
                        <ul class="mb-0 mt-3 list-disc pl-5">
                            @for (t of g.tips; track t) {
                                <li>{{ t }}</li>
                            }
                        </ul>
                    }
                }
            </section>
        }
    `
})
export class PageGuideComponent {
    private key = signal('');
    private extra = signal<GuidePlace[]>([]);

    /** key of the entry in PAGE_GUIDES */
    @Input({ required: true }) set guideKey(v: string) {
        this.key.set(v);
    }
    /** places that depend on the screen state (for example the page tab chosen in Page Banners) */
    @Input() set extraPlaces(v: GuidePlace[]) {
        this.extra.set(v ?? []);
    }

    open = signal(this.read());
    guide = computed<PageGuide | undefined>(() => PAGE_GUIDES[this.key()]);
    places = computed(() => [...(this.guide()?.appearsOn ?? []), ...this.extra()]);
    /** screens with no website place say so */
    noSite = true;

    private read(): boolean {
        try {
            return localStorage.getItem(STORAGE_KEY) !== '0';
        } catch {
            return true;
        }
    }

    toggle(): void {
        const next = !this.open();
        this.open.set(next);
        try {
            localStorage.setItem(STORAGE_KEY, next ? '1' : '0');
        } catch {
            /* storage may be blocked: the panel simply is not remembered */
        }
    }

    site(path: string): string {
        return `${environment.siteUrl}${path}`;
    }
}
