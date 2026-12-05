import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Clipboard } from '@angular/cdk/clipboard';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { utcMsToLocalDate } from '@/shared/utils/calendar-date.util';
import { deadlineInfo, employmentTypeLabel, experienceText, JobCircular, JobCircularStatus, salaryText, skillList, statusSeverity } from '../../models/job-circular.model';
import { JobCircularService } from '../../services/job-circular.service';
import { HiringStepsEditor } from '../hiring-steps-editor/hiring-steps-editor';

@Component({
    selector: 'app-job-circular-detail',
    imports: [CommonModule, ButtonModule, ConfirmDialogModule, SkeletonModule, TagModule, ToastModule, HiringStepsEditor],
    providers: [MessageService, ConfirmationService],
    templateUrl: './job-circular-detail.html'
})
export class JobCircularDetail implements OnInit {
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private service = inject(JobCircularService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);
    private clipboard = inject(Clipboard);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    statusSeverity = statusSeverity;
    employmentTypeLabel = employmentTypeLabel;
    salaryText = salaryText;
    experienceText = experienceText;
    utcMsToLocalDate = utcMsToLocalDate;

    item = signal<JobCircular | null>(null);
    loading = signal(true);
    busy = signal(false);

    skills = computed(() => skillList(this.item()?.skills));
    deadline = computed(() => {
        const c = this.item();
        return c ? deadlineInfo(c.deadline, c.status) : null;
    });
    /** Subject line candidates should use when applying by email, so the intake can match the circular. */
    applySubject = computed(() => `Application for ${this.item()?.title ?? ''} [${this.item()?.code ?? ''}]`);

    ngOnInit(): void {
        this.load(+this.route.snapshot.paramMap.get('id')!);
    }

    private load(id: number) {
        this.loading.set(true);
        this.service.getById(id).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.item.set(res.data);
                } else {
                    this.toast('error', res.message || 'Job circular not found');
                    this.router.navigate(['/recruitment/job-circulars']);
                }
                this.loading.set(false);
            },
            error: (err) => {
                this.toast('error', err?.error?.message || 'Failed to load job circular');
                this.loading.set(false);
            }
        });
    }

    /** Multi-line text → list items (blank lines dropped, leading bullets stripped). */
    lines(text: string | null | undefined): string[] {
        return (text ?? '')
            .split(/\r?\n/)
            .map((l) => l.replace(/^\s*[-•*]\s*/, '').trim())
            .filter((l) => l.length > 0);
    }

    back() {
        this.router.navigate(['/recruitment/job-circulars']);
    }

    viewCandidates() {
        this.router.navigate(['/recruitment/candidates'], { queryParams: { circular: this.item()!.id } });
    }

    edit() {
        this.router.navigate(['/recruitment/job-circulars', this.item()!.id, 'edit']);
    }

    changeStatus(status: JobCircularStatus) {
        const c = this.item();
        if (!c) return;
        this.busy.set(true);
        this.service.setStatus(c.id, status).subscribe({
            next: (res) => {
                this.busy.set(false);
                if (res.success) {
                    this.toast('success', status === 'Published' ? 'Circular published' : status === 'Closed' ? 'Circular closed' : 'Moved to draft');
                    this.load(c.id);
                } else {
                    this.toast('error', res.message || 'Could not change status');
                }
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'Could not change status');
            }
        });
    }

    confirmClose() {
        this.confirmationService.confirm({
            message: 'Closing stops new applications for this circular. You can reopen it later.',
            header: 'Close circular',
            icon: 'pi pi-lock',
            accept: () => this.changeStatus('Closed')
        });
    }

    confirmDelete() {
        const c = this.item();
        if (!c) return;
        this.confirmationService.confirm({
            message: `Delete <strong>${c.title}</strong> (${c.code})? This cannot be undone.`,
            header: 'Delete job circular',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(c.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.toast('success', `${c.code} deleted`);
                            this.back();
                        } else {
                            this.toast('error', res.message || 'Delete failed');
                        }
                    },
                    error: (err) => this.toast('error', err?.error?.message || 'Delete failed')
                });
            }
        });
    }

    copy(text: string, what: string) {
        const ok = this.clipboard.copy(text);
        this.toast(ok ? 'success' : 'error', ok ? `${what} copied` : 'Copy failed');
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 3500 });
    }
}
