import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { SelectButtonModule } from 'primeng/selectbutton';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { utcMsToLocalDate } from '@/shared/utils/calendar-date.util';
import { LETTER_TYPE_LABEL, Letter, SendResult, formatSalary, isActiveLetter, letterStatusSeverity } from '../../models/letter.model';
import { LetterService } from '../../services/letter.service';

/** One letter: PDF preview, send by email / WhatsApp, record the candidate's answer, withdraw. */
@Component({
    selector: 'app-letter-detail',
    imports: [CommonModule, FormsModule, ButtonModule, CheckboxModule, ConfirmDialogModule, DialogModule, SelectButtonModule, SkeletonModule, TagModule, TextareaModule, ToastModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './letter-detail.html'
})
export class LetterDetail implements OnInit, OnDestroy {
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private service = inject(LetterService);
    private sanitizer = inject(DomSanitizer);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);
    private menuStore = inject(MenuStore);

    typeLabel = LETTER_TYPE_LABEL;
    statusSeverity = letterStatusSeverity;
    formatSalary = formatSalary;
    utcMsToLocalDate = utcMsToLocalDate;

    answerOptions = [
        { label: 'Accepted', value: 'Accepted' },
        { label: 'Declined', value: 'Declined' }
    ];

    item = signal<Letter | null>(null);
    siblings = signal<Letter[]>([]);
    loading = signal(true);
    busy = signal(false);
    previewUrl = signal<SafeResourceUrl | null>(null);
    private rawUrl: string | null = null;
    private pdfBlob: Blob | null = null;

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.OfferLetters, PermissionEnum.Write));
    canDelete = computed(() => this.menuStore.hasPermission(ContentKeyEnum.OfferLetters, PermissionEnum.Delete));

    /** An accepted offer can lead to an appointment letter if none is active yet. */
    canCreateAppointment = computed(() => {
        const l = this.item();
        return !!l && l.type === 'Offer' && l.status === 'Accepted' && !this.siblings().some((s) => s.type === 'Appointment' && isActiveLetter(s));
    });

    // send dialog
    sendOpen = false;
    sendEmail = true;
    sendWhatsApp = false;
    sendResults = signal<SendResult[]>([]);

    // answer dialog
    answerOpen = false;
    answer: 'Accepted' | 'Declined' = 'Accepted';
    answerNote = '';

    ngOnInit(): void {
        this.load(+this.route.snapshot.paramMap.get('id')!);
    }

    ngOnDestroy(): void {
        if (this.rawUrl) URL.revokeObjectURL(this.rawUrl);
    }

    load(id: number) {
        this.service.getById(id).subscribe({
            next: (res) => {
                if (!res.success || !res.data) {
                    this.toast('error', res.message || 'Letter not found');
                    this.back();
                    return;
                }
                this.item.set(res.data);
                this.loading.set(false);
                this.loadPreview(id);
                this.service.getAll(res.data.candidate_id).subscribe({ next: (r) => this.siblings.set(r.data ?? []), error: () => this.siblings.set([]) });
            },
            error: (err) => {
                this.toast('error', err?.error?.message || 'Failed to load the letter');
                this.loading.set(false);
            }
        });
    }

    private loadPreview(id: number) {
        this.service.pdf(id).subscribe({
            next: (blob) => {
                this.pdfBlob = blob;
                if (this.rawUrl) URL.revokeObjectURL(this.rawUrl);
                this.rawUrl = URL.createObjectURL(blob);
                this.previewUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(this.rawUrl));
            },
            error: () => this.previewUrl.set(null)
        });
    }

    back() {
        this.router.navigate(['/recruitment/offers']);
    }

    edit() {
        this.router.navigate(['/recruitment/offers', this.item()!.id, 'edit']);
    }

    openCandidate() {
        this.router.navigate(['/recruitment/candidates', this.item()!.candidate_id]);
    }

    createAppointment() {
        this.router.navigate(['/recruitment/offers/new'], { queryParams: { candidate: this.item()!.candidate_id, type: 'Appointment' } });
    }

    download() {
        const l = this.item();
        if (!l || !this.pdfBlob) return;
        const url = URL.createObjectURL(this.pdfBlob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `${l.type === 'Offer' ? 'Offer_Letter' : 'Appointment_Letter'}_${l.reference_no}.pdf`;
        a.click();
        setTimeout(() => URL.revokeObjectURL(url), 10_000);
    }

    // ── Send ──
    openSend() {
        const l = this.item()!;
        this.sendResults.set([]);
        this.sendEmail = !!l.candidate_email;
        this.sendWhatsApp = !l.candidate_email && !!l.candidate_phone;
        this.sendOpen = true;
    }

    send() {
        const l = this.item();
        if (!l) return;
        if (!this.sendEmail && !this.sendWhatsApp) return this.toast('error', 'Choose email, WhatsApp, or both.');
        this.busy.set(true);
        this.service.send(l.id, this.sendEmail, this.sendWhatsApp).subscribe({
            next: (res) => {
                this.busy.set(false);
                this.sendResults.set(res.results ?? []);
                if (res.success) {
                    this.toast('success', 'Letter sent');
                    this.load(l.id);
                } else if (!res.results?.length) {
                    this.toast('error', res.message || 'The letter could not be sent');
                }
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'The letter could not be sent');
            }
        });
    }

    // ── Answer ──
    openAnswer() {
        this.answer = 'Accepted';
        this.answerNote = '';
        this.answerOpen = true;
    }

    saveAnswer() {
        const l = this.item();
        if (!l) return;
        this.busy.set(true);
        this.service.respond(l.id, this.answer, this.answerNote.trim() || null).subscribe({
            next: (res) => {
                this.busy.set(false);
                if (res.success) {
                    this.answerOpen = false;
                    this.toast('success', `Recorded as ${this.answer.toLowerCase()}`);
                    this.load(l.id);
                } else {
                    this.toast('error', res.message || 'Could not record the answer');
                }
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'Could not record the answer');
            }
        });
    }

    withdraw() {
        const l = this.item();
        if (!l) return;
        this.confirmationService.confirm({
            message: `Withdraw ${l.reference_no}? The link the candidate received will stop working. You can issue a new letter afterwards.`,
            header: 'Withdraw letter',
            icon: 'pi pi-undo',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.withdraw(l.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.toast('success', 'Letter withdrawn');
                            this.load(l.id);
                        } else {
                            this.toast('error', res.message || 'Could not withdraw');
                        }
                    },
                    error: (err) => this.toast('error', err?.error?.message || 'Could not withdraw')
                });
            }
        });
    }

    confirmDelete() {
        const l = this.item();
        if (!l) return;
        this.confirmationService.confirm({
            message: `Delete the draft ${l.reference_no}?`,
            header: 'Delete draft',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(l.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.toast('success', 'Draft deleted');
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
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 4500 });
    }
}
