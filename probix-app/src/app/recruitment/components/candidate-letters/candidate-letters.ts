import { CommonModule } from '@angular/common';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { LETTER_TYPE_LABEL, Letter, formatSalary, isActiveLetter, letterStatusSeverity } from '../../models/letter.model';
import { LetterService } from '../../services/letter.service';

/** Offer / appointment letters of one candidate, with the next action when there is one. */
@Component({
    selector: 'app-candidate-letters',
    imports: [CommonModule, ButtonModule, SkeletonModule, TagModule],
    templateUrl: './candidate-letters.html'
})
export class CandidateLetters implements OnInit {
    candidateId = input.required<number>();
    /** The Probix user created when this candidate joined, if any. */
    userId = input<number | null>(null);
    candidateStatus = input<string>('');

    private service = inject(LetterService);
    private router = inject(Router);
    private menuStore = inject(MenuStore);

    typeLabel = LETTER_TYPE_LABEL;
    statusSeverity = letterStatusSeverity;
    formatSalary = formatSalary;

    letters = signal<Letter[]>([]);
    readyForOffer = signal(false);
    loading = signal(true);

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.OfferLetters, PermissionEnum.Write));
    canCreateAppointment = computed(() => {
        const all = this.letters();
        return all.some((l) => l.type === 'Offer' && l.status === 'Accepted') && !all.some((l) => l.type === 'Appointment' && isActiveLetter(l));
    });

    /** Accepted offer, not yet an employee, and the viewer can add employees. */
    canConvert = computed(
        () =>
            !this.userId() &&
            this.candidateStatus() !== 'Joined' &&
            this.candidateStatus() !== 'Rejected' &&
            this.letters().some((l) => l.status === 'Accepted') &&
            (this.menuStore.hasPermission(ContentKeyEnum.AddEmployee, PermissionEnum.Write) || this.menuStore.hasPermission(ContentKeyEnum.UserManagement, PermissionEnum.Write))
    );

    convertToEmployee() {
        this.router.navigate(['/profile/create'], { queryParams: { candidate: this.candidateId() } });
    }

    openEmployee() {
        const id = this.userId();
        if (id) this.router.navigate(['/profile', id]);
    }

    ngOnInit(): void {
        let pending = 2;
        const done = () => {
            if (--pending === 0) this.loading.set(false);
        };
        this.service.getAll(this.candidateId()).subscribe({
            next: (res) => {
                this.letters.set(res.data ?? []);
                done();
            },
            error: () => done()
        });
        this.service.getReady().subscribe({
            next: (res) => {
                this.readyForOffer.set((res.data ?? []).some((c) => c.id === this.candidateId()));
                done();
            },
            error: () => done()
        });
    }

    open(l: Letter) {
        this.router.navigate(['/recruitment/offers', l.id]);
    }

    create(type: 'Offer' | 'Appointment') {
        this.router.navigate(['/recruitment/offers/new'], { queryParams: { candidate: this.candidateId(), type } });
    }
}
