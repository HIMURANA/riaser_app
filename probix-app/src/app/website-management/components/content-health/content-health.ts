import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { environment } from '@/environments/environment';
import { ApiResponse } from '../../services/faq.service';

interface HealthIssue {
    severity: 'error' | 'warning';
    area: string;
    what: string;
    fix: string;
}

interface HealthReport {
    summary: { errors: number; warnings: number; sections: number; blocks: number; pages: number };
    issues: HealthIssue[];
}

/**
 * "Content Health": a read-only report of website rows the public site cannot show (unknown or unregistered keys),
 * rows that repeat each other, singleton drift and content saved in one language only. Nothing is changed from here;
 * each issue says what to fix by hand.
 */
@Component({
    selector: 'app-content-health',
    imports: [CommonModule, ButtonModule, TagModule],
    template: `
        <div class="card">
            <div class="mb-4 flex flex-wrap items-start justify-between gap-3">
                <div class="min-w-0 flex-1">
                    <h2 class="m-0 text-2xl font-semibold">Content Health</h2>
                    <p class="mb-0 mt-1 text-muted-color">A read-only check of the website content. Nothing is changed here: each item says what to fix.</p>
                </div>
                <p-button label="Check again" icon="pi pi-refresh" [outlined]="true" [loading]="loading()" (onClick)="load()" />
            </div>

            @if (error()) {
                <p class="text-red-600">{{ error() }}</p>
            }

            @if (report(); as r) {
                <div class="mb-4 grid grid-cols-2 gap-3 md:grid-cols-5">
                    <div class="rounded-lg border border-surface p-3"><div class="text-sm text-muted-color">Errors</div><div class="text-xl font-semibold">{{ r.summary.errors }}</div></div>
                    <div class="rounded-lg border border-surface p-3"><div class="text-sm text-muted-color">Warnings</div><div class="text-xl font-semibold">{{ r.summary.warnings }}</div></div>
                    <div class="rounded-lg border border-surface p-3"><div class="text-sm text-muted-color">Page sections</div><div class="text-xl font-semibold">{{ r.summary.sections }}</div></div>
                    <div class="rounded-lg border border-surface p-3"><div class="text-sm text-muted-color">Content blocks</div><div class="text-xl font-semibold">{{ r.summary.blocks }}</div></div>
                    <div class="rounded-lg border border-surface p-3"><div class="text-sm text-muted-color">Pages</div><div class="text-xl font-semibold">{{ r.summary.pages }}</div></div>
                </div>

                @if (r.issues.length === 0) {
                    <p class="text-green-700">No problems found.</p>
                } @else {
                    <ul class="m-0 grid list-none gap-2 p-0">
                        @for (i of r.issues; track $index) {
                            <li class="rounded-lg border border-surface p-3">
                                <div class="mb-1 flex flex-wrap items-center gap-2">
                                    <p-tag [value]="i.severity === 'error' ? 'Error' : 'Warning'" [severity]="i.severity === 'error' ? 'danger' : 'warn'" />
                                    <span class="text-sm text-muted-color">{{ i.area }}</span>
                                </div>
                                <div class="font-medium">{{ i.what }}</div>
                                <div class="mt-1 text-sm text-muted-color">{{ i.fix }}</div>
                            </li>
                        }
                    </ul>
                }
            }
        </div>
    `
})
export class ContentHealth {
    private http = inject(HttpClient);

    loading = signal(false);
    error = signal('');
    report = signal<HealthReport | null>(null);

    constructor() {
        this.load();
    }

    load(): void {
        this.loading.set(true);
        this.error.set('');
        this.http.get<ApiResponse<HealthReport>>(`${environment.apiBaseUrl}/website-content-health`).subscribe({
            next: (res) => {
                this.loading.set(false);
                if (res.success && res.data) this.report.set(res.data);
                else this.error.set(res.message ?? 'The check could not be run.');
            },
            error: (e) => {
                this.loading.set(false);
                this.error.set(e?.status === 403 ? "You don't have permission to view this." : 'The check could not be run.');
            }
        });
    }
}
