import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { CANDIDATE_SOURCE_LABEL, CANDIDATE_STATUS_OPTIONS, Candidate, CandidateStatus, candidateStatusLabel, candidateStatusSeverity, initials, whatsappLink } from '../../models/candidate.model';
import { skillList } from '../../models/job-circular.model';
import { CandidateService } from '../../services/candidate.service';
import { CandidatePipeline } from '../candidate-pipeline/candidate-pipeline';
import { CandidateMessages } from '../candidate-messages/candidate-messages';
import { CandidateLetters } from '../candidate-letters/candidate-letters';
import { CandidateStep } from '../../models/hiring.model';

@Component({
    selector: 'app-candidate-detail',
    imports: [CommonModule, FormsModule, ButtonModule, ConfirmDialogModule, SelectModule, SkeletonModule, TagModule, ToastModule, CandidatePipeline, CandidateMessages, CandidateLetters],
    providers: [MessageService, ConfirmationService],
    templateUrl: './candidate-detail.html'
})
export class CandidateDetail implements OnInit {
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private service = inject(CandidateService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    statusOptions = CANDIDATE_STATUS_OPTIONS;
    statusSeverity = candidateStatusSeverity;
    statusLabel = candidateStatusLabel;
    sourceLabel = CANDIDATE_SOURCE_LABEL;
    initials = initials;
    readonly acceptedTypes = '.pdf,.docx,.jpg,.jpeg,.png';

    item = signal<Candidate | null>(null);
    loading = signal(true);
    busy = signal(false);

    skills = computed(() => skillList(this.item()?.skills));
    whatsapp = computed(() => whatsappLink(this.item()?.phone ?? null));
    messages = viewChild(CandidateMessages);
    canViewLetters = computed(() => this.menuStore.hasPermission(ContentKeyEnum.OfferLetters, PermissionEnum.Read));
    canViewPipeline = computed(() => this.menuStore.hasPermission(ContentKeyEnum.HiringPipeline, PermissionEnum.Read));

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.Candidates, PermissionEnum.Write));

    ngOnInit(): void {
        this.load(+this.route.snapshot.paramMap.get('id')!);
    }

    private load(id: number) {
        this.service.getById(id).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    this.item.set(res.data);
                } else {
                    this.toast('error', res.message || 'Candidate not found');
                    this.back();
                }
                this.loading.set(false);
            },
            error: (err) => {
                this.toast('error', err?.error?.message || 'Failed to load candidate');
                this.loading.set(false);
            }
        });
    }

    /** Pipeline changed the candidate (e.g. rejected after a failed step): refresh status and the contact log. */
    onPipelineChanged() {
        const id = this.item()?.id;
        if (id) this.load(id);
    }

    onContact(step: CandidateStep) {
        this.messages()?.openComposer(step);
    }

    back() {
        this.router.navigate(['/recruitment/candidates']);
    }

    edit() {
        this.router.navigate(['/recruitment/candidates', this.item()!.id, 'edit']);
    }

    openCircular() {
        const id = this.item()?.job_circular_id;
        if (id) this.router.navigate(['/recruitment/job-circulars', id]);
    }

    changeStatus(status: CandidateStatus) {
        const c = this.item();
        if (!c || status === c.status) return;
        const previous = c.status;
        this.item.set({ ...c, status });
        this.service.setStatus(c.id, status).subscribe({
            next: (res) => {
                if (res.success) {
                    this.toast('success', `Marked as ${candidateStatusLabel(status)}`);
                } else {
                    this.item.set({ ...c, status: previous });
                    this.toast('error', res.message || 'Could not change status');
                }
            },
            error: (err) => {
                this.item.set({ ...c, status: previous });
                this.toast('error', err?.error?.message || 'Could not change status');
            }
        });
    }

    downloadCv() {
        const c = this.item();
        if (!c) return;
        this.service.downloadCv(c.id).subscribe({
            next: (res) => {
                const blob = res.body;
                if (!blob) return this.toast('error', 'The CV could not be downloaded');
                const url = URL.createObjectURL(blob);
                const link = document.createElement('a');
                link.href = url;
                link.download = c.cv_original_name || 'cv';
                link.click();
                setTimeout(() => URL.revokeObjectURL(url), 10_000);
            },
            error: () => this.toast('error', 'The CV could not be downloaded')
        });
    }

    onCvSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        const c = this.item();
        if (!file || !c) return;
        if (file.size > 5 * 1024 * 1024) return this.toast('error', 'The CV is larger than 5 MB.');

        this.busy.set(true);
        this.service.uploadCv(c.id, file, true).subscribe({
            next: (res) => {
                this.busy.set(false);
                if (!res.success) return this.toast('error', res.message || 'Could not upload the CV');
                this.toast('success', res.ai_message ? 'CV uploaded (AI could not read it)' : 'CV uploaded');
                this.load(c.id);
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'Could not upload the CV');
            }
        });
    }

    reparse() {
        const c = this.item();
        if (!c) return;
        this.busy.set(true);
        this.service.reparse(c.id).subscribe({
            next: (res) => {
                this.busy.set(false);
                if (res.success) {
                    this.toast('success', 'Empty fields were filled from the CV');
                    this.load(c.id);
                } else {
                    this.toast('error', res.message || 'Could not read the CV');
                }
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'Could not read the CV');
            }
        });
    }

    confirmDelete() {
        const c = this.item();
        if (!c) return;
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

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 3500 });
    }
}
