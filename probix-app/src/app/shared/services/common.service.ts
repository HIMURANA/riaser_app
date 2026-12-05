import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { Observable } from 'rxjs';

import { environment } from '@/environments/environment';

const API_BASE = environment.apiBaseUrl;

import dayjs from 'dayjs';
import weekday from 'dayjs/plugin/weekday';
import duration from 'dayjs/plugin/duration';

dayjs.extend(weekday);
dayjs.extend(duration);

@Injectable({
    providedIn: 'root'
})
export class CommonService {
    apiUrl = (path: string) => `${API_BASE}/${path}`;

    constructor(private http: HttpClient) {}

    getRoles(): Observable<any> {
        return this.http.get(this.apiUrl('role'));
    }

    public getTimeDifferenceFromCurrentTime(value?: Date | null): string {
        if (value && value !== undefined) {
            const startTime = dayjs(value);
            const currentTime = dayjs();
            const diff = dayjs.duration(currentTime.diff(startTime));
            return diff.format('HH:mm:ss').toString();
        }
        return '00:00:00';
    }

    getMinutesFromTime(date: Date | null): number {
        if (!date) return 0;

        const hours = date.getHours();
        const minutes = date.getMinutes();

        return hours * 60 + minutes;
    }

    convertMinutesToDate(minutes: number): Date {
        const today = new Date();

        const hours = Math.floor(minutes / 60);
        const mins = minutes % 60;

        return new Date(today.getFullYear(), today.getMonth(), today.getDate(), hours, mins, 0, 0);
    }

    isOffDay(offDays: number[]): boolean {
        const today = new Date().getDay();
        return offDays.includes(today);
    }

    hasKeys(obj: any): boolean {
        if (!obj) {
            return false;
        }
        return Object.keys(obj).length === 0;
    }

    isObject(obj: any): boolean {
        if (!obj) {
            return false;
        }
        return Object.getPrototypeOf(obj) === Object.prototype;
    }

    private getUploadBase(): string {
        return environment.apiBaseUrl.replace(/\/api\/?$/i, '');
    }

    public getFullImageUrl(imgUrl?: string | null): string | null {
        if (!imgUrl) {
            return null;
        }

        const trimmed = imgUrl.trim();
        if (!trimmed) {
            return null;
        }

        if (/^https?:\/\//i.test(trimmed)) {
            return trimmed;
        }

        if (trimmed.startsWith('/')) {
            return `${this.getUploadBase()}${trimmed}`;
        }

        return `${this.getUploadBase()}/uploads/${trimmed}`;
    }

    public getAvatarUrl(imgUrl?: string | null, fallbackName?: string, options?: { size?: number; background?: string; color?: string; defaultSrc?: string }): string {
        const fullImgUrl = this.getFullImageUrl(imgUrl);
        if (fullImgUrl) {
            return fullImgUrl;
        }

        const name = fallbackName?.trim();
        if (name) {
            const size = options?.size ?? 64;
            const background = options?.background ?? '10b981';
            const color = options?.color ?? 'fff';
            return `https://ui-avatars.com/api/?name=${encodeURIComponent(name)}&background=${background}&color=${color}&bold=true&size=${size}`;
        }

        return options?.defaultSrc ?? 'assets/layout/images/avatar.png';
    }
}
