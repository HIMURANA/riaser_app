import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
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
import { MasterDataStore } from '@/store/master/master-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { utcMsToLocalDate } from '@/shared/utils/calendar-date.util';
import { deadlineInfo, employmentTypeLabel, experienceText, JobCircular, JobCircularStatus, salaryText, statusSeverity } from '../../models/job-circular.model';
import { JobCircularService } from '../../services/job-circular.service';

type StatusFilter = 'All' | JobCircularStatus;

@Component({
    selector: 'app-job-circular-list',
    imports: [CommonModule, FormsModule, ButtonModule, ConfirmDialogModule, IconFieldModule, InputIconModule, InputTextModule, SelectModule, SkeletonModule, TagModule, ToastModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './job-circular-list.html'
})
export class JobCircularList implements OnInit {
    private service = inject(JobCircularService);
    private router = inject(Router);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);
    private masterStore = inject(MasterDataStore);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    // Template helpers
    statusSeverity = statusSeverity;
    employmentTypeLabel = employmentTypeLabel;
    salaryText = salaryText;
    experienceText = experienceText;
    deadlineInfo = deadlineInfo;
    utcMsToLocalDate = utcMsToLocalDate;

    items = signal<JobCircular[]>([]);
    loading = signal(true);
    search = signal('');
    statusFilter = signal<StatusFilter>('All');
    departmentFilter = signal<number | null>(null);

    departments = computed(() => this.masterStore.items().departments);

    counts = computed(() => {
        const all = this.items();
        return {
            All: all.length,
            Published: all.filter((x) => x.status === 'Published').length,
            Draft: all.filter((x) => x.status === 'Draft').length,
            Closed: all.filter((x) => x.status === 'Closed').length
        };
    });

    tiles = computed(() => {
        const c = this.counts();
        return [
            { key: 'All' as StatusFilter, label: 'All circulars', count: c.All, icon: 'pi pi-list', tone: 'text-primary' },
            { key: 'Published' as StatusFilter, label: 'Published', count: c.Published, icon: 'pi pi-check-circle', tone: 'text-green-500' },
            { key: 'Draft' as StatusFilter, label: 'Drafts', count: c.Draft, icon: 'pi pi-pencil', tone: 'text-amber-500' },
            { key: 'Closed' as StatusFilter, label: 'Closed', count: c.Closed, icon: 'pi pi-lock', tone: 'text-surface-500' }
        ];
    });

    filtered = computed(() => {
        const term = this.search().trim().toLowerCase();
        const status = this.statusFilter();
        const dept = this.departmentFilter();
        return this.items().filter((x) => {
            if (status !== 'All' && x.status !== status) return false;
            if (dept != null && x.department_id !== dept) return false;
            if (!term) return true;
            return [x.title, x.code, x.department_name, x.branch_name, x.location].some((v) => (v ?? '').toLowerCase().includes(term));
        });
    });

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.service.getAll().subscribe({
            next: (res) => {
                if (res.success) this.items.set(res.data ?? []);
                else this.toast('error', res.message || 'Failed to load job circulars');
                this.loading.set(false);
            },
            error: (err) => {
                this.toast('error', err?.error?.message || 'Failed to load job circulars');
                this.loading.set(false);
            }
        });
    }

    open(item: JobCircular) {
        this.router.navigate(['/recruitment/job-circulars', item.id]);
    }

    create() {
        this.router.navigate(['/recruitment/job-circulars/new']);
    }

    edit(item: JobCircular, event: Event) {
        event.stopPropagation();
        this.router.navigate(['/recruitment/job-circulars', item.id, 'edit']);
    }

    remove(item: JobCircular, event: Event) {
        event.stopPropagation();
        this.confirmationService.confirm({
            message: `Delete <strong>${item.title}</strong> (${item.code})? This cannot be undone.`,
            header: 'Delete job circular',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.toast('success', `${item.code} deleted`);
                            this.items.update((list) => list.filter((x) => x.id !== item.id));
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
