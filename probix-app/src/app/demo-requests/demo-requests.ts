import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { MessageService } from 'primeng/api';

import { environment } from '@/environments/environment';

interface DemoRequestRow {
    id: number;
    name: string;
    phone: string;
    email: string;
    company?: string | null;
    status: 'Pending' | 'Approved' | 'Rejected' | 'Revoked';
    createdAt: number;
    approvedAt?: number | null;
    expiresAt?: number | null;
    lastAccessAt?: number | null;
    accessCount: number;
}

const API = `${environment.apiBaseUrl}/demo`;

/** Admin screen: approve / reject / revoke prospects' requests for the read-only Leonis HR demo. */
@Component({
    selector: 'app-demo-requests',
    standalone: true,
    imports: [CommonModule, TableModule, ButtonModule, TagModule, DialogModule, InputTextModule, DatePipe],
    template: `
        <div class="card">
            <div class="flex items-center justify-between mb-4">
                <div>
                    <h3 class="m-0">Demo Requests</h3>
                    <p class="text-surface-500 m-0 mt-1">Approve a request to create a 3-day, read-only demo link for the prospect.</p>
                </div>
                <p-button icon="pi pi-refresh" label="Refresh" severity="secondary" [outlined]="true" (onClick)="load()" [loading]="loading()" />
            </div>

            <p-table [value]="rows()" [loading]="loading()" [paginator]="rows().length > 15" [rows]="15" responsiveLayout="scroll" styleClass="p-datatable-sm">
                <ng-template #header>
                    <tr>
                        <th>Visitor</th>
                        <th>Contact</th>
                        <th>Requested</th>
                        <th>Status</th>
                        <th>Access until</th>
                        <th>Visits</th>
                        <th style="width: 18rem">Actions</th>
                    </tr>
                </ng-template>
                <ng-template #body let-r>
                    <tr>
                        <td>
                            <div class="font-semibold">{{ r.name }}</div>
                            <div class="text-surface-500 text-sm">{{ r.company }}</div>
                        </td>
                        <td>
                            <div>{{ r.phone }}</div>
                            <div class="text-surface-500 text-sm">{{ r.email }}</div>
                        </td>
                        <td>{{ r.createdAt | date: 'dd MMM yyyy, hh:mm a' }}</td>
                        <td><p-tag [value]="label(r)" [severity]="severity(r)" /></td>
                        <td>{{ r.expiresAt ? (r.expiresAt | date: 'dd MMM yyyy, hh:mm a') : '—' }}</td>
                        <td>
                            {{ r.accessCount }}
                            @if (r.lastAccessAt) {
                                <span class="text-surface-500 text-sm"> · last {{ r.lastAccessAt | date: 'dd MMM, hh:mm a' }}</span>
                            }
                        </td>
                        <td>
                            <div class="flex gap-2 flex-wrap">
                                @if (r.status === 'Pending') {
                                    <p-button size="small" icon="pi pi-check" label="Approve" (onClick)="approve(r)" [loading]="busyId() === r.id" />
                                    <p-button size="small" icon="pi pi-times" label="Reject" severity="danger" [outlined]="true" (onClick)="act(r, 'reject')" [disabled]="busyId() === r.id" />
                                } @else if (r.status === 'Approved' && !isExpired(r)) {
                                    <p-button size="small" icon="pi pi-refresh" label="New link" severity="secondary" [outlined]="true" (onClick)="approve(r)" [loading]="busyId() === r.id" />
                                    <p-button size="small" icon="pi pi-ban" label="Revoke" severity="danger" [outlined]="true" (onClick)="act(r, 'revoke')" [disabled]="busyId() === r.id" />
                                } @else {
                                    <p-button size="small" icon="pi pi-replay" label="Approve again" severity="secondary" [outlined]="true" (onClick)="approve(r)" [loading]="busyId() === r.id" />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
                <ng-template #emptymessage>
                    <tr>
                        <td colspan="7" class="text-center text-surface-500 py-6">No demo requests yet.</td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <p-dialog header="Demo link ready" [(visible)]="linkVisible" [modal]="true" [style]="{ width: '34rem' }" [breakpoints]="{ '640px': '95vw' }">
            <p class="mt-0">
                Valid until <b>{{ linkExpires() | date: 'dd MMM yyyy, hh:mm a' }}</b
                >. {{ whatsAppSent() ? 'It was also sent to the visitor on WhatsApp.' : 'Copy it and send it to the visitor (WhatsApp could not be used automatically).' }}
            </p>
            <div class="flex gap-2">
                <input pInputText class="flex-1" [value]="link()" readonly (focus)="$any($event.target).select()" />
                <p-button icon="pi pi-copy" label="Copy" (onClick)="copy()" />
            </div>
            <p class="text-surface-500 text-sm mb-0 mt-3">For security this link is shown only once. Use "New link" to issue another.</p>
        </p-dialog>
    `
})
export class DemoRequests implements OnInit {
    private http = inject(HttpClient);
    private toast = inject(MessageService);

    rows = signal<DemoRequestRow[]>([]);
    loading = signal(false);
    busyId = signal<number | null>(null);

    linkVisible = false;
    link = signal('');
    linkExpires = signal<number | null>(null);
    whatsAppSent = signal(false);

    ngOnInit(): void {
        this.load();
    }

    load(): void {
        this.loading.set(true);
        this.http.get<{ success: boolean; data: DemoRequestRow[] }>(`${API}/requests`).subscribe({
            next: (res) => {
                this.rows.set(res.data ?? []);
                this.loading.set(false);
            },
            error: () => {
                this.loading.set(false);
                this.toast.add({ severity: 'error', summary: 'Error', detail: 'Could not load demo requests.' });
            }
        });
    }

    isExpired(r: DemoRequestRow): boolean {
        return !!r.expiresAt && r.expiresAt < Date.now();
    }

    label(r: DemoRequestRow): string {
        return r.status === 'Approved' && this.isExpired(r) ? 'Expired' : r.status;
    }

    severity(r: DemoRequestRow): 'success' | 'warn' | 'danger' | 'secondary' {
        switch (this.label(r)) {
            case 'Approved':
                return 'success';
            case 'Pending':
                return 'warn';
            case 'Rejected':
            case 'Revoked':
                return 'danger';
            default:
                return 'secondary';
        }
    }

    approve(r: DemoRequestRow): void {
        this.busyId.set(r.id);
        this.http.post<{ success: boolean; data: { link: string; expiresAt: number; whatsAppSent: boolean } }>(`${API}/requests/${r.id}/approve`, {}).subscribe({
            next: (res) => {
                this.busyId.set(null);
                this.link.set(res.data.link);
                this.linkExpires.set(res.data.expiresAt);
                this.whatsAppSent.set(res.data.whatsAppSent);
                this.linkVisible = true;
                this.load();
            },
            error: (e) => {
                this.busyId.set(null);
                this.toast.add({ severity: 'error', summary: 'Error', detail: e?.error?.message ?? 'Approval failed.' });
            }
        });
    }

    act(r: DemoRequestRow, action: 'reject' | 'revoke'): void {
        this.busyId.set(r.id);
        this.http.post(`${API}/requests/${r.id}/${action}`, {}).subscribe({
            next: () => {
                this.busyId.set(null);
                this.load();
            },
            error: (e) => {
                this.busyId.set(null);
                this.toast.add({ severity: 'error', summary: 'Error', detail: e?.error?.message ?? 'Action failed.' });
            }
        });
    }

    copy(): void {
        navigator.clipboard?.writeText(this.link()).then(
            () => this.toast.add({ severity: 'success', summary: 'Copied', detail: 'Demo link copied.' }),
            () => this.toast.add({ severity: 'warn', summary: 'Copy failed', detail: 'Select the link and copy it manually.' })
        );
    }
}
