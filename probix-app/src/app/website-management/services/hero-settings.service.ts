import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from './faq.service';

export type HeroMode = 'video' | 'slider';

export interface HeroAudit {
    id: number;
    name?: string | null;
    at?: number | null;
}

export interface HeroSettings {
    mode: HeroMode;
    video_path?: string | null;
    poster_path?: string | null;
    slide_interval_seconds: number;
    eyebrow_en?: string | null;
    eyebrow_bn?: string | null;
    title_en: string;
    title_bn: string;
    subtitle_en: string;
    subtitle_bn: string;
    created?: HeroAudit | null;
    updated?: HeroAudit | null;
}

export interface HeroSlide {
    id?: number;
    image_path: string;
    alt_en?: string | null;
    alt_bn?: string | null;
    status: boolean;
}

export interface HeroResponse {
    exists: boolean;
    settings: HeroSettings | null;
    slides: HeroSlide[];
}

export interface HeroSaveRequest {
    mode: HeroMode;
    video_path?: string | null;
    poster_path?: string | null;
    slide_interval_seconds: number;
    eyebrow_en?: string | null;
    eyebrow_bn?: string | null;
    title_en: string;
    title_bn: string;
    subtitle_en: string;
    subtitle_bn: string;
    slides: HeroSlide[];
}

@Injectable({ providedIn: 'root' })
export class HeroSettingsService {
    private url = `${environment.apiBaseUrl}/hero-settings`;

    constructor(private http: HttpClient) {}

    /** page: 'home' (home hero) or 'properties' (banner on the properties page) */
    get(page = 'home'): Observable<ApiResponse<HeroResponse>> {
        return this.http.get<ApiResponse<HeroResponse>>(this.url, { params: { page } });
    }

    save(dto: HeroSaveRequest, page = 'home'): Observable<ApiResponse<null>> {
        return this.http.put<ApiResponse<null>>(this.url, dto, { params: { page } });
    }
}
