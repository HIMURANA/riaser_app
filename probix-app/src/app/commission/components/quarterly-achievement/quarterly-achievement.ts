import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { QuarterlyAchievementService, QuarterlyAchievementRow } from '../../services/quarterly-achievement.service';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

const QUARTER_OPTIONS = [
    { label: 'Q1 (Jan–Mar)', value: 1 },
    { label: 'Q2 (Apr–Jun)', value: 2 },
    { label: 'Q3 (Jul–Sep)', value: 3 },
    { label: 'Q4 (Oct–Dec)', value: 4 }
];

/**
 * Read-only quarterly achievement / red-zone dashboard: shows each person's quarterly target vs. earned commission
 * (derived server-side as sum of the 3 relevant MonthlyTarget rows vs. sum of SaleCommissionEntry amounts for the
 * quarter). >=100% is certificate-eligible per the policy; <50% is flagged "Red Zone" for management review — this
 * component never automates a payout or termination, it only surfaces the numbers. See services/quarterly-achievement.service.ts
 * for the (not-yet-implemented) backend endpoint this depends on.
 */
@Component({
    selector: 'app-quarterly-achievement',
    standalone: true,
    imports: [CommonModule, FormsModule, SelectModule, InputNumberModule, TableModule, TagModule],
    templateUrl: './quarterly-achievement.html'
})
export class QuarterlyAchievement implements OnInit {
    private achievementService = inject(QuarterlyAchievementService);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    quarterOptions = QUARTER_OPTIONS;

    year = new Date().getFullYear();
    quarter = Math.floor(new Date().getMonth() / 3) + 1;

    items = signal<QuarterlyAchievementRow[]>([]);
    loading = signal(false);
    loadError = signal<string | null>(null);

    ngOnInit() {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.loadError.set(null);
        this.achievementService.getAll(this.year, this.quarter).subscribe({
            next: (res) => {
                this.loading.set(false);
                if (res.success) this.items.set(res.data || []);
            },
            error: () => {
                this.loading.set(false);
                this.loadError.set('Could not load quarterly achievement data. This dashboard depends on a backend endpoint that may not be available yet.');
            }
        });
    }

    statusSeverity(row: QuarterlyAchievementRow): 'success' | 'danger' | 'info' {
        if (row.achievement_percent >= 100) return 'success';
        if (row.achievement_percent < 50) return 'danger';
        return 'info';
    }

    statusLabel(row: QuarterlyAchievementRow): string {
        if (row.achievement_percent >= 100) return 'Certificate Eligible';
        if (row.achievement_percent < 50) return 'Red Zone';
        return 'On Track';
    }
}
