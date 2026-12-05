import { CommonModule } from '@angular/common';
import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { Subject, debounceTime } from 'rxjs';

import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { INQUIRY_KIND_LABEL, INQUIRY_STATUSES, InquiryService, InquiryStatus, PropertyInquiry, inquirySeverity } from '../../services/inquiry.service';

/** Inbox of enquiries visitors send from public property pages (call back / site visit / price details / message). */
@Component({
    selector: 'app-inquiry-list',
    imports: [CommonModule, FormsModule, ButtonModule, IconFieldModule, InputIconModule, InputTextModule, SelectModule, TableModule, TagModule, ToastModule],
    providers: [MessageService],
    templateUrl: './inquiry-list.html'
})
export class InquiryList implements OnInit, OnDestroy {
    private service = inject(InquiryService);
    private messages = inject(MessageService);
    menuStore = inject(MenuStore);

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    statusOptions = INQUIRY_STATUSES;
    kindLabel: Record<string, string> = INQUIRY_KIND_LABEL;
    severity = inquirySeverity;

    items = signal<PropertyInquiry[]>([]);
    total = signal(0);
    counts = signal<Partial<Record<InquiryStatus, number>>>({});
    loading = signal(true);
    first = signal(0);
    rows = signal(20);
    search = signal('');
    status = signal<InquiryStatus | null>(null);

    private search$ = new Subject<string>();
    private sub = this.search$.pipe(debounceTime(350)).subscribe(() => this.reload());

    ngOnInit() {
        this.load();
    }

    ngOnDestroy() {
        this.sub.unsubscribe();
    }

    onSearch(v: string) {
        this.search.set(v);
        this.search$.next(v);
    }

    setStatus(s: InquiryStatus | null) {
        this.status.set(s);
        this.reload();
    }

    reload() {
        this.first.set(0);
        this.load();
    }

    onLazy(e: TableLazyLoadEvent) {
        this.first.set(e.first ?? 0);
        this.rows.set(e.rows ?? 20);
        this.load();
    }

    private load() {
        this.loading.set(true);
        const page = Math.floor(this.first() / this.rows()) + 1;
        this.service.list({ page, page_size: this.rows(), search: this.search(), status: this.status() }).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.items.set(res.data.items);
                    this.total.set(res.data.total);
                    this.counts.set(res.data.status_counts ?? {});
                }
                this.loading.set(false);
            },
            error: (err) => {
                this.loading.set(false);
                this.toast('error', err?.status === 403 ? "You don't have permission to view property inquiries." : err?.error?.message || 'Could not load inquiries');
            }
        });
    }

    canEdit() {
        return this.menuStore.hasPermission(ContentKeyEnum.PropertyInquiries, PermissionEnum.Write);
    }

    changeStatus(row: PropertyInquiry, status: InquiryStatus) {
        const previous = row.status;
        this.service.update(row.id, { status }).subscribe({
            next: () => this.load(),
            error: (err) => {
                row.status = previous;
                this.toast('error', err?.error?.message || 'Could not update the status');
            }
        });
    }

    saveNote(row: PropertyInquiry, note: string) {
        if ((row.note ?? '') === note) return;
        this.service.update(row.id, { note }).subscribe({
            next: () => (row.note = note),
            error: (err) => this.toast('error', err?.error?.message || 'Could not save the note')
        });
    }

    /** Local 01XXXXXXXXX -> wa.me international form. */
    whatsapp(phone: string) {
        return `https://wa.me/880${phone.replace(/^0/, '')}`;
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messages.add({ severity, summary: severity === 'error' ? 'Error' : 'Done', detail });
    }
}
