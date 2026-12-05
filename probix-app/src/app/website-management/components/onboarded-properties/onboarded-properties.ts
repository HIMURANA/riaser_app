import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ToastModule } from 'primeng/toast';
import { TagModule } from 'primeng/tag';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { MenuStore } from '@/store/user/menu.store';
import { environment } from '@/environments/environment';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { ApiResponse } from '../../services/faq.service';

interface Item {
    id: number;
    property_id: string | null;
    title: string | null;
    public_description: string | null;
    purpose: string;
    type: string | null;
    area: string | null;
    price: number | null;
    is_published: boolean;
    onboarded_at: number;
    tags: string[];
}
interface Payload {
    total: number;
    published: number;
    hidden: number;
    items: Item[];
}

const TAGS = [
    { key: 'hot', label: 'Hot', help: 'Shown in the "Hot" tab on the Home page.' },
    { key: 'urgent', label: 'Urgent', help: 'Shown in the "Urgent sale" tab on the Home page.' },
    { key: 'exclusive', label: 'Exclusive', help: 'Shown in the "Exclusive" tab on the Home page.' }
];

/**
 * "Onboarded Properties": every property that was approved for onboarding, with what the website shows about it. Edit the PI code
 * (the public Property ID), the title and the public description, show or hide it on the website, and give it Home-page tags.
 */
@Component({
    selector: 'app-onboarded-properties',
    imports: [CommonModule, FormsModule, ButtonModule, DialogModule, InputTextModule, TextareaModule, ToggleSwitchModule, ToastModule, TagModule, IconFieldModule, InputIconModule, PageGuideComponent],
    providers: [MessageService],
    templateUrl: './onboarded-properties.html'
})
export class OnboardedProperties implements OnInit {
    private http = inject(HttpClient);
    private message = inject(MessageService);
    menuStore = inject(MenuStore);

    readonly tagOptions = TAGS;
    readonly pageSize = 20;
    items: Item[] = [];
    total = 0;
    counts = { published: 0, hidden: 0 };
    state: 'all' | 'published' | 'hidden' = 'all';
    query = '';
    page = 1;
    loading = false;
    private timer?: ReturnType<typeof setTimeout>;

    dialog = false;
    saving = false;
    editing: Item | null = null;
    form = { property_id: '', title: '', public_description: '', is_published: false, tags: [] as string[] };
    formError = '';

    get canWrite(): boolean {
        return this.menuStore.hasPermission('onboarded_properties', 'write');
    }

    get pages(): number {
        return Math.max(1, Math.ceil(this.total / this.pageSize));
    }

    ngOnInit(): void {
        this.load();
    }

    load(): void {
        this.loading = true;
        this.http.get<ApiResponse<Payload>>(`${environment.apiBaseUrl}/website-properties`, { params: { q: this.query, state: this.state, page: this.page, page_size: this.pageSize } }).subscribe({
            next: (res) => {
                this.loading = false;
                if (!res.success || !res.data) return;
                this.items = res.data.items;
                this.total = res.data.total;
                this.counts = { published: res.data.published, hidden: res.data.hidden };
            },
            error: (e) => {
                this.loading = false;
                this.message.add({ severity: 'error', summary: 'Error', detail: e?.status === 403 ? "You don't have permission to view this." : 'Failed to load.' });
            }
        });
    }

    onSearch(): void {
        clearTimeout(this.timer);
        this.timer = setTimeout(() => {
            this.page = 1;
            this.load();
        }, 350);
    }

    setState(s: 'all' | 'published' | 'hidden'): void {
        this.state = s;
        this.page = 1;
        this.load();
    }

    go(delta: number): void {
        this.page = Math.min(this.pages, Math.max(1, this.page + delta));
        this.load();
    }

    edit(item: Item): void {
        this.editing = item;
        this.form = { property_id: item.property_id ?? '', title: item.title ?? '', public_description: item.public_description ?? '', is_published: item.is_published, tags: [...item.tags] };
        this.formError = '';
        this.dialog = true;
    }

    toggleTag(key: string): void {
        this.form.tags = this.form.tags.includes(key) ? this.form.tags.filter((t) => t !== key) : [...this.form.tags, key];
    }

    save(): void {
        if (!this.editing) return;
        this.formError = '';
        if (!this.form.property_id.trim()) {
            this.formError = 'PI code is required.';
            return;
        }
        this.saving = true;
        const body = { propertyId: this.form.property_id, title: this.form.title, publicDescription: this.form.public_description, isPublished: this.form.is_published, tags: this.form.tags };
        this.http.patch<ApiResponse<unknown>>(`${environment.apiBaseUrl}/website-properties/${this.editing.id}`, body).subscribe({
            next: (res) => {
                this.saving = false;
                if (!res.success) {
                    this.formError = res.message ?? 'Not saved.';
                    return;
                }
                this.dialog = false;
                this.message.add({ severity: 'success', summary: 'Saved', detail: 'The website shows the change within about a minute.' });
                this.load();
            },
            error: (e) => {
                this.saving = false;
                this.formError = e?.status === 403 ? "You don't have permission to do this." : 'Save failed.';
            }
        });
    }

    money(n: number | null): string {
        return n == null ? '' : new Intl.NumberFormat('en-BD', { maximumFractionDigits: 0 }).format(n);
    }

    tagLabel(key: string): string {
        return this.tagOptions.find((t) => t.key === key)?.label ?? key;
    }

    siteUrl(item: Item): string {
        return `${environment.siteUrl}/properties/${encodeURIComponent((item.property_id ?? '').replace(/\s+/g, '-'))}`;
    }
}
