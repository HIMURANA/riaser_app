import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';

const API_BASE = environment.apiBaseUrl;

export interface QuarterlyAchievementRow {
    user_id: number;
    user_name: string;
    branch_id?: number | null;
    branch_name?: string | null;
    purpose: number;
    target_amount: number;
    earned_amount: number;
    achievement_percent: number;
}

/** GET /Report/QuarterlyCommissionAchievement: per advisor and purpose, the quarter's share of the branch target against commission earned (needs read access to Monthly Targets). */
@Injectable({ providedIn: 'root' })
export class QuarterlyAchievementService {
    constructor(private http: HttpClient) {}

    getAll(year: number, quarter: number): Observable<{ success: boolean; data: QuarterlyAchievementRow[] }> {
        return this.http.get<{ success: boolean; data: QuarterlyAchievementRow[] }>(`${API_BASE}/Report/QuarterlyCommissionAchievement?year=${year}&quarter=${quarter}`);
    }
}
