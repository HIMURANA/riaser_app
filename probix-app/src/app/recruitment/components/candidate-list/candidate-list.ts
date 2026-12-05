import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { CANDIDATE_SOURCE_LABEL, Candidate, CandidateStatus, candidateStatusLabel, candidateStatusSeverity, initials } from '../../models/candidate.model';
import { CandidateService } from '../../services/candidate.service';

type StatusFilter = 'All' | CandidateStatus;
const UNASSIGNED = -1;

@Component({
    selector: 'app-candidate-list',
    imports: [CommonModule, FormsModule, ButtonModule, ConfirmDialogModule, IconFieldModule, InputIconModule, InputTextModule, SelectModule, SkeletonModule, TagModule, ToastModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './candidate-list.html'
})
export class CandidateList implements OnInit {
    private service = inject(CandidateService);
    private router = inject(Router);
    private route = inject(ActivatedRoute);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    statusLabel = candidateStatusLabel;
    statusSeverity = candidateStatusSeverity;
    initials = initials;
    sourceLabel = CANDIDATE_SOURCE_LABEL;

    items = signal<Candidate[]>([]);
    loading = signal(true);
    search = signal('');
    statusFilter = signal<StatusFilter>('All');
    circularFilter = signal<number | null>(null);

    /** Circulars that have candidates, plus "Unassigned" when some applications matched no circular. */
    circularOptions = computed(() => {
        const seen = new Map<number, string>();
        let hasUnassigned = false;
        for (const c of this.items()) {
            if (c.job_circular_id == null) hasUnassigned = true;
            else seen.set(c.job_circular_id, `${c.job_circular_code} · ${c.job_circular_title}`);
        }
        const options = [...seen.entries()].map(([id, label]) => ({ id, label }));
        if (hasUnassigned) options.unshift({ id: UNASSIGNED, label: 'Unassigned (no circular)' });
        return options;
    });

    unassignedCount = computed(() => this.items().filter((c) => c.job_circular_id == null).length);

    tiles = computed(() => {
        const all = this.items();
        const count = (s: CandidateStatus) => all.filter((c) => c.status === s).length;
        return [
            { key: 'All' as StatusFilter, label: 'All candidates', count: all.length, icon: 'pi pi-users', tone: 'text-primary' },
            { key: 'Applied' as StatusFilter, label: 'New', count: count('Applied'), icon: 'pi pi-inbox', tone: 'text-sky-500' },
            { key: 'InProcess' as StatusFilter, label: 'In process', count: count('InProcess'), icon: 'pi pi-spinner', tone: 'text-amber-500' },
            { key: 'Offered' as StatusFilter, label: 'Offered', count: count('Offered'), icon: 'pi pi-envelope', tone: 'text-violet-500' },
            { key: 'Rejected' as StatusFilter, label: 'Rejected', count: count('Rejected'), icon: 'pi pi-times-circle', tone: 'text-red-500' }
        ];
    });

    filtered = computed(() => {
        const term = this.search().trim().toLowerCase();
        const status = this.statusFilter();
        const circular = this.circularFilter();
        return this.items().filter((c) => {
            if (status !== 'All' && c.status !== status) return false;
            if (circular === UNASSIGNED && c.job_circular_id != null) return false;
            if (circular != null && circular !== UNASSIGNED && c.job_circular_id !== circular) return false;
            if (!term) return true;
            return [c.name, c.email, c.phone, c.current_position, c.current_company, c.skills, c.job_circular_code].some((v) => (v ?? '').toLowerCase().includes(term));
        });
    });

    ngOnInit(): void {
        const fromQuery = Number(this.route.snapshot.queryParamMap.get('circular'));
        if (fromQuery) this.circularFilter.set(fromQuery);
        this.load();
    }

    load() {
        this.loading.set(true);
        this.service.getAll().subscribe({
            next: (res) => {
                if (res.success) this.items.set(res.data ?? []);
                else this.toast('error', res.message || 'Failed to load candidates');
                this.loading.set(false);
            },
            error: (err) => {
                this.toast('error', err?.error?.message || 'Failed to load candidates');
                this.loading.set(false);
            }
        });
    }

    open(c: Candidate) {
        this.router.navigate(['/recruitment/candidates', c.id]);
    }

    create() {
        this.router.navigate(['/recruitment/candidates/new'], { queryParams: this.circularFilter() && this.circularFilter() !== UNASSIGNED ? { circular: this.circularFilter() } : {} });
    }

    edit(c: Candidate, event: Event) {
        event.stopPropagation();
        this.router.navigate(['/recruitment/candidates', c.id, 'edit']);
    }

    remove(c: Candidate, event: Event) {
        event.stopPropagation();
        this.confirmationService.confirm({
            message: `Delete <strong>${c.name}</strong> and their CV? This cannot be undone.`,
            header: 'Delete candidate',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(c.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.toast('success', `${c.name} deleted`);
                            this.items.update((list) => list.filter((x) => x.id !== c.id));
                        } else {
                            this.toast('error', res.message || 'Delete failed');
                        }
                    },
                    error: (err) => this.toast('error', err?.error?.message || 'Delete failed')
                });
            }
        });
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 3500 });
    }
}
