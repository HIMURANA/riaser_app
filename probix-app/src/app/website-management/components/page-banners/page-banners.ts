import { Component, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';
import { environment } from '@/environments/environment';
import { HomeHero } from '../home-hero/home-hero';

interface BannerPage {
    key: string;
    label: string;
    sitePath: string;
}

const SCOPES: Record<string, { title: string; pages: BannerPage[] }> = {
    home: { title: 'Home Banner', pages: [{ key: 'home', label: 'Home', sitePath: '/' }] },
    properties: {
        title: 'Property Banners',
        pages: [
            { key: 'properties', label: 'Properties list', sitePath: '/properties' },
            { key: 'add-property', label: 'Add property', sitePath: '/add-property' }
        ]
    },
    projects: { title: 'Project Banners', pages: [{ key: 'projects', label: 'Projects', sitePath: '/projects' }] },
    guides: {
        title: 'Guide Banners',
        pages: [
            { key: 'area-guides', label: 'Area guides', sitePath: '/area-guides' },
            { key: 'property-guide', label: 'Property guide', sitePath: '/real-estate-solutions' },
            { key: 'loan-calculator', label: 'Loan calculator', sitePath: '/loan-calculator' }
        ]
    },
    services: {
        title: 'Service Banners',
        pages: [
            { key: 'land-calculator', label: 'Land calculator', sitePath: '/land-area-calculator' },
            { key: 'home-loan', label: 'Home loan', sitePath: '/home-loan' },
            { key: 'interior', label: 'Interior', sitePath: '/interior' }
        ]
    },
    blog: { title: 'Blog Banner', pages: [{ key: 'blog', label: 'Blog', sitePath: '/blog' }] },
    company: {
        title: 'Company Banners',
        pages: [
            { key: 'about', label: 'About us', sitePath: '/about-us' },
            { key: 'career', label: 'Career', sitePath: '/career' },
            { key: 'contact', label: 'Contact us', sitePath: '/contact-us' },
            { key: 'privacy', label: 'Privacy policy', sitePath: '/privacy' }
        ]
    }
};

/**
 * "Page Banners": the picture / slideshow / video behind the heading at the top of each public page, one tab per page of the menu group.
 * (Pages whose top is their own content, such as a property, project, article or job, do not have a banner.)
 */
@Component({
    selector: 'app-page-banners',
    imports: [CommonModule, HomeHero],
    template: `
        <div class="card mb-4">
            <div class="flex flex-wrap items-start justify-between gap-3">
                <div class="min-w-0 flex-1">
                    <h2 class="m-0 text-2xl font-semibold">{{ scope().title }}</h2>
                    <p class="mb-0 mt-1 text-muted-color">Choose the page, then add a picture, a slideshow or a short video for its top banner.</p>
                </div>
                <a [href]="siteUrl()" target="_blank" rel="noopener" class="p-button p-button-outlined p-button-secondary p-button-sm shrink-0 no-underline"><i class="pi pi-external-link mr-2"></i><span class="p-button-label">View on site</span></a>
            </div>
            @if (scope().pages.length > 1) {
                <div class="-mx-1 mt-4 flex gap-2 overflow-x-auto px-1 pb-1" role="tablist">
                    @for (p of scope().pages; track p.key) {
                        <button
                            type="button"
                            role="tab"
                            [attr.aria-selected]="p.key === current()"
                            (click)="pick(p.key)"
                            class="shrink-0 rounded-full border px-4 py-2 text-sm font-medium transition-colors"
                            [class]="p.key === current() ? 'border-primary bg-primary text-primary-contrast' : 'border-surface bg-surface-0 hover:bg-surface-100 dark:bg-surface-900'"
                        >
                            {{ p.label }}
                        </button>
                    }
                </div>
            }
        </div>
        @for (p of [currentPage()]; track p.key) {
            <app-home-hero [page]="p.key" [title]="p.label + ' banner'" [sitePath]="p.sitePath" />
        }
    `
})
export class PageBanners {
    private route = inject(ActivatedRoute);
    private scopeName = toSignal(this.route.paramMap.pipe(map((p) => p.get('scope') ?? 'properties')), { initialValue: 'properties' });

    scope = computed(() => SCOPES[this.scopeName()] ?? SCOPES['properties']);
    private picked = signal('');
    /** the chosen tab, or the first page of the group when the group changed */
    current = computed(() => {
        const routePage = this.route.snapshot.queryParamMap.get('page');
        const preferred = routePage && this.scope().pages.some((p) => p.key === routePage) ? routePage : this.picked();
        return this.scope().pages.some((p) => p.key === preferred) ? preferred : this.scope().pages[0].key;
    });
    currentPage = computed(() => this.scope().pages.find((p) => p.key === this.current())!);
    siteUrl = computed(() => `${environment.siteUrl}${this.currentPage().sitePath}`);

    pick(key: string): void {
        this.picked.set(key);
    }
}
