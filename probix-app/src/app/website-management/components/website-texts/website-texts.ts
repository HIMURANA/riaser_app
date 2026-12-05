import { Component, inject, OnInit } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { MenuStore } from '@/store/user/menu.store';
import { environment } from '@/environments/environment';
import { ApiResponse } from '../../services/faq.service';

interface Pair {
    en: string;
    bn: string;
}
interface TextRow {
    ns: string;
    key: string;
    def: Pair;
    /** the staff's replacement, if any */
    saved: { en: string | null; bn: string | null } | null;
    /** what is typed in the boxes */
    en: string;
    bn: string;
    saving: boolean;
    error: string | null;
}
interface Payload {
    catalog: Record<string, Record<string, Pair>>;
    overrides: { ns: string; key: string; en: string | null; bn: string | null }[];
}

interface Scope {
    title: string;
    description: string;
    /** content key of the menu this screen is opened from (permission) */
    key: string;
    namespaces: string[];
    sitePath?: string;
}

const NS_LABEL: Record<string, string> = {
    Home: 'Home page',
    Hero: 'Home search panel',
    Faq: 'FAQ section',
    Footer: 'Footer',
    Nav: 'Header menu',
    Header: 'Header',
    Common: 'Common',
    Meta: 'Site name and default SEO',
    NotFound: 'Page not found',
    Pending: 'Coming soon notes',
    Units: 'Units',
    Listing: 'Properties list',
    Property: 'Property cards',
    PropertyDetail: 'Property details',
    Search: 'Search panel',
    AddProperty: 'Add property',
    Lookup: 'Property ID lookup',
    PropertyId: 'Property ID search',
    Ai: 'AI assistant',
    Projects: 'Projects',
    Areas: 'Area guides',
    PropertyGuide: 'Property guide',
    Loan: 'Loan calculator',
    Land: 'Land calculator',
    HomeLoan: 'Home loan',
    Interior: 'Interior',
    Blog: 'Blog',
    About: 'About us',
    Career: 'Career',
    Contact: 'Contact us',
    Privacy: 'Privacy policy'
};

const SCOPES: Record<string, Scope> = {
    all: { title: 'Website Texts', description: 'Header, footer, home page and the texts shared by every page.', key: 'website_texts', namespaces: ['Home', 'Hero', 'Faq', 'Footer', 'Nav', 'Header', 'Common', 'Meta', 'NotFound', 'Pending', 'Units'], sitePath: '/' },
    properties: {
        title: 'Property Texts',
        description: 'Every text of the properties list, property details, search panel and Add Property pages.',
        key: 'website_texts_properties',
        namespaces: ['Listing', 'PropertyDetail', 'Property', 'Search', 'AddProperty', 'Lookup', 'PropertyId', 'Ai'],
        sitePath: '/properties'
    },
    projects: { title: 'Project Texts', description: 'Every text of the Projects pages.', key: 'website_texts_projects', namespaces: ['Projects'], sitePath: '/projects' },
    guides: { title: 'Guide Texts', description: 'Every text of the Area guides, Property guide and Loan calculator pages.', key: 'website_texts_guides', namespaces: ['Areas', 'PropertyGuide', 'Loan'], sitePath: '/area-guides' },
    services: { title: 'Service Texts', description: 'Every text of the Land calculator, Home loan and Interior pages.', key: 'website_texts_services', namespaces: ['Land', 'HomeLoan', 'Interior'], sitePath: '/home-loan' },
    blog: { title: 'Blog Texts', description: 'Every text of the Blog pages (list, article, comments).', key: 'website_texts_blog', namespaces: ['Blog'], sitePath: '/blog' },
    company: { title: 'Company Texts', description: 'Every text of the About us, Career, Contact and Privacy pages.', key: 'website_texts_company', namespaces: ['About', 'Career', 'Contact', 'Privacy'], sitePath: '/about-us' }
};

/** Page namespaces whose title / description / banner texts are edited in "Page Texts" instead. */
const BANNER_KEYS = new Set(['eyebrow', 'title', 'subtitle']);
const PAGE_NAMESPACES = new Set(['Projects', 'Areas', 'PropertyGuide', 'Loan', 'Land', 'HomeLoan', 'Interior', 'Blog', 'About', 'Career', 'Contact', 'AddProperty', 'Privacy', 'Listing']);
const PAGE_SIZE = 20;

/**
 * "Website Texts": every sentence of the public website's pages (the built-in message files) with the staff's replacement.
 * One screen, opened from the menu of each website group with that group's pages (route /website-management/texts/:scope).
 * Saved replacements go live within a minute, no deployment needed. {placeholders} and <tags> of a text must stay as they are (checked by the server).
 */
@Component({
    selector: 'app-website-texts',
    imports: [PageGuideComponent, CommonModule, FormsModule, ButtonModule, InputTextModule, TextareaModule, IconFieldModule, InputIconModule, TagModule, ToastModule, ToggleSwitchModule],
    providers: [MessageService],
    templateUrl: './website-texts.html'
})
export class WebsiteTexts implements OnInit {
    private http = inject(HttpClient);
    private route = inject(ActivatedRoute);
    private message = inject(MessageService);
    menuStore = inject(MenuStore);

    scope!: Scope;
    rows: TextRow[] = [];
    loading = false;
    loadFailed = false;
    namespace = '';
    query = '';
    onlyEdited = false;
    page = 0;

    readonly label = (ns: string) => NS_LABEL[ns] ?? ns;

    ngOnInit(): void {
        this.route.paramMap.subscribe((p) => {
            this.scope = SCOPES[p.get('scope') ?? 'all'] ?? SCOPES['all'];
            this.namespace = this.scope.namespaces[0];
            this.query = '';
            this.page = 0;
            this.load();
        });
    }

    get canWrite(): boolean {
        return this.menuStore.hasPermission(this.scope.key, 'write');
    }

    siteUrl(): string {
        return `${environment.siteUrl}${this.scope.sitePath ?? ''}`;
    }

    load(): void {
        this.loading = true;
        this.loadFailed = false;
        this.http.get<ApiResponse<Payload>>(`${environment.apiBaseUrl}/website-texts`, { params: { ns: this.scope.namespaces.join(',') } }).subscribe({
            next: (res) => {
                this.loading = false;
                if (!res.success || !res.data) {
                    this.loadFailed = true;
                    return;
                }
                const saved = new Map(res.data.overrides.map((o) => [`${o.ns}|${o.key}`, { en: o.en, bn: o.bn }]));
                const rows: TextRow[] = [];
                for (const ns of this.scope.namespaces) {
                    for (const [key, def] of Object.entries(res.data.catalog[ns] ?? {})) {
                        if (PAGE_NAMESPACES.has(ns) && BANNER_KEYS.has(key)) continue; // edited in Page Texts
                        const s = saved.get(`${ns}|${key}`) ?? null;
                        rows.push({ ns, key, def, saved: s, en: s?.en ?? def.en, bn: s?.bn ?? def.bn, saving: false, error: null });
                    }
                }
                this.rows = rows;
            },
            error: (e) => {
                this.loading = false;
                this.loadFailed = true;
                this.message.add({ severity: 'error', summary: 'Error', detail: e?.status === 403 ? "You don't have permission to view this." : 'Failed to load the texts.' });
            }
        });
    }

    get shown(): TextRow[] {
        const q = this.query.trim().toLowerCase();
        return this.rows.filter((r) => (q ? true : r.ns === this.namespace) && (!this.onlyEdited || r.saved) && (!q || r.key.toLowerCase().includes(q) || r.def.en.toLowerCase().includes(q) || r.def.bn.toLowerCase().includes(q) || (r.saved?.en ?? '').toLowerCase().includes(q)));
    }

    get pageRows(): TextRow[] {
        return this.shown.slice(this.page * PAGE_SIZE, (this.page + 1) * PAGE_SIZE);
    }

    get pages(): number {
        return Math.max(1, Math.ceil(this.shown.length / PAGE_SIZE));
    }

    count(ns: string): number {
        return this.rows.filter((r) => r.ns === ns).length;
    }

    editedCount(ns: string): number {
        return this.rows.filter((r) => r.ns === ns && r.saved).length;
    }

    pick(ns: string): void {
        this.namespace = ns;
        this.query = '';
        this.page = 0;
    }

    onFilter(): void {
        this.page = 0;
    }

    /** "banksTitle" -> "Banks title" */
    title(key: string): string {
        const last = key.split('.').slice(-1)[0];
        const words = last.replace(/([a-z0-9])([A-Z])/g, '$1 $2').replace(/[_-]/g, ' ');
        return words.charAt(0).toUpperCase() + words.slice(1);
    }

    dirty(r: TextRow): boolean {
        return r.en !== (r.saved?.en ?? r.def.en) || r.bn !== (r.saved?.bn ?? r.def.bn);
    }

    boxRows(text: string): number {
        return Math.min(6, Math.max(2, Math.ceil(text.length / 60)));
    }

    save(r: TextRow): void {
        r.saving = true;
        r.error = null;
        // a box left equal to the built-in text means "no replacement"
        const en = r.en.trim() === r.def.en ? null : r.en.trim() || null;
        const bn = r.bn.trim() === r.def.bn ? null : r.bn.trim() || null;
        this.http.put<ApiResponse<unknown>>(`${environment.apiBaseUrl}/website-texts`, { namespace: r.ns, key: r.key, en, bn }).subscribe({
            next: (res) => {
                r.saving = false;
                if (!res.success) {
                    r.error = res.message ?? 'Not saved.';
                    return;
                }
                r.saved = en || bn ? { en, bn } : null;
                r.en = en ?? r.def.en;
                r.bn = bn ?? r.def.bn;
                this.message.add({ severity: 'success', summary: 'Saved', detail: 'Live on the website within a minute.', life: 2500 });
            },
            error: (e) => {
                r.saving = false;
                r.error = e?.status === 403 ? "You don't have permission to do this." : 'Save failed.';
            }
        });
    }

    reset(r: TextRow): void {
        r.en = r.def.en;
        r.bn = r.def.bn;
        this.save(r);
    }
}
