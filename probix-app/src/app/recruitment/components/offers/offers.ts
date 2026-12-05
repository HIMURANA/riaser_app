import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectButtonModule } from 'primeng/selectbutton';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { initials } from '../../models/candidate.model';
import { LETTER_STATUS_OPTIONS, LETTER_TYPE_LABEL, Letter, LetterStatus, ReadyCandidate, formatSalary, isActiveLetter, letterStatusSeverity } from '../../models/letter.model';
import { LetterService } from '../../services/letter.service';

/** Candidates ready for an offer, and every offer / appointment letter issued so far. */
@Component({
    selector: 'app-offers',
    imports: [CommonModule, FormsModule, ButtonModule, IconFieldModule, InputIconModule, InputTextModule, SelectButtonModule, SkeletonModule, TagModule],
    templateUrl: './offers.html'
})
export class Offers implements OnInit {
    private service = inject(LetterService);
    private router = inject(Router);
    menuStore = inject(MenuStore);

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    statusOptions = LETTER_STATUS_OPTIONS;
    typeLabel = LETTER_TYPE_LABEL;
    statusSeverity = letterStatusSeverity;
    formatSalary = formatSalary;
    initials = initials;

    ready = signal<ReadyCandidate[]>([]);
    letters = signal<Letter[]>([]);
    loading = signal(true);
    error = signal<string | null>(null);
    search = signal('');
    statusFilter = signal<LetterStatus | 'All'>('All');

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.OfferLetters, PermissionEnum.Write));

    /** Accepted offers that don't have an active appointment letter yet. */
    awaitingAppointment = computed(() => {
        const all = this.letters();
        return all.filter((l) => l.type === 'Offer' && l.status === 'Accepted' && !all.some((a) => a.type === 'Appointment' && a.candidate_id === l.candidate_id && isActiveLetter(a)));
    });

    filtered = computed(() => {
        const term = this.search().trim().toLowerCase();
        const status = this.statusFilter();
        return this.letters().filter((l) => {
            if (status !== 'All' && l.status !== status) return false;
            if (!term) return true;
            return [l.candidate_name, l.reference_no, l.designation, l.job_circular_code].some((v) => (v ?? '').toLowerCase().includes(term));
        });
    });

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.error.set(null);
        let pending = 2;
        const done = () => {
            if (--pending === 0) this.loading.set(false);
        };

        this.service.getReady().subscribe({
            next: (res) => {
                if (res.success) this.ready.set(res.data ?? []);
                else this.error.set(res.message || 'Could not load candidates');
                done();
            },
            error: (err) => {
                this.error.set(err?.error?.message || 'Could not load candidates');
                done();
            }
        });
        this.service.getAll().subscribe({
            next: (res) => {
                if (res.success) this.letters.set(res.data ?? []);
                done();
            },
            error: () => done()
        });
    }

    createOffer(c: ReadyCandidate) {
        this.router.navigate(['/recruitment/offers/new'], { queryParams: { candidate: c.id, type: 'Offer' } });
    }

    createAppointment(l: Letter, event?: Event) {
        event?.stopPropagation();
        this.router.navigate(['/recruitment/offers/new'], { queryParams: { candidate: l.candidate_id, type: 'Appointment' } });
    }

    open(l: Letter) {
        this.router.navigate(['/recruitment/offers', l.id]);
    }

    openCandidate(c: ReadyCandidate) {
        this.router.navigate(['/recruitment/candidates', c.id]);
    }
}
