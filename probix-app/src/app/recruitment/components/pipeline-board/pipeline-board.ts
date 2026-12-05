import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { initials } from '../../models/candidate.model';
import { Board, BoardCandidate, stepStatusSeverity, stepTypeIcon } from '../../models/hiring.model';
import { JobCircular } from '../../models/job-circular.model';
import { HiringService } from '../../services/hiring.service';
import { JobCircularService } from '../../services/job-circular.service';

interface Column {
    key: string;
    title: string;
    icon: string;
    hint: string | null;
    cards: BoardCandidate[];
}

/** One job circular's candidates laid out by the step they are currently on. */
@Component({
    selector: 'app-pipeline-board',
    imports: [CommonModule, FormsModule, ButtonModule, SelectModule, SkeletonModule, TagModule],
    templateUrl: './pipeline-board.html'
})
export class PipelineBoard implements OnInit {
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private circularService = inject(JobCircularService);
    private hiring = inject(HiringService);

    initials = initials;
    stepStatusSeverity = stepStatusSeverity;

    circulars = signal<{ id: number; label: string }[]>([]);
    selectedId = signal<number | null>(null);
    board = signal<Board | null>(null);
    loadingCirculars = signal(true);
    loadingBoard = signal(false);
    error = signal<string | null>(null);

    columns = computed<Column[]>(() => {
        const b = this.board();
        if (!b) return [];
        const by = (key: string) => b.candidates.filter((c) => c.column === key);
        return [
            { key: 'not_started', title: 'Not started', icon: 'pi pi-inbox', hint: 'Open a candidate and start the hiring process', cards: by('not_started') },
            ...b.steps.map((s) => ({ key: String(s.id), title: s.name, icon: stepTypeIcon(s.step_type), hint: s.pass_mark != null ? `Pass mark ${s.pass_mark}` : null, cards: by(String(s.id)) })),
            { key: 'completed', title: 'All steps passed', icon: 'pi pi-check-circle', hint: 'Ready for the offer stage', cards: by('completed') }
        ];
    });

    ngOnInit(): void {
        this.circularService.getAll().subscribe({
            next: (res) => {
                const list: JobCircular[] = res.success ? (res.data ?? []) : [];
                this.circulars.set(list.map((c) => ({ id: c.id, label: `${c.code} · ${c.title}` })));
                this.loadingCirculars.set(false);

                const fromQuery = Number(this.route.snapshot.queryParamMap.get('circular'));
                const first = list.find((c) => c.status === 'Published') ?? list[0];
                const initial = fromQuery && list.some((c) => c.id === fromQuery) ? fromQuery : first?.id;
                if (initial) this.select(initial);
            },
            error: () => {
                this.loadingCirculars.set(false);
                this.error.set("You don't have access to job circulars, so a circular can't be chosen.");
            }
        });
    }

    select(id: number | null) {
        this.selectedId.set(id);
        this.board.set(null);
        this.error.set(null);
        if (!id) return;
        this.loadingBoard.set(true);
        this.hiring.getBoard(id).subscribe({
            next: (res) => {
                this.loadingBoard.set(false);
                if (res.success && res.data) this.board.set(res.data);
                else this.error.set(res.message || 'Could not load the pipeline');
            },
            error: (err) => {
                this.loadingBoard.set(false);
                this.error.set(err?.error?.message || 'Could not load the pipeline');
            }
        });
    }

    open(c: BoardCandidate) {
        this.router.navigate(['/recruitment/candidates', c.id]);
    }

    manageSteps() {
        const id = this.selectedId();
        if (id) this.router.navigate(['/recruitment/job-circulars', id]);
    }
}
