import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';

const API = `${environment.apiBaseUrl}/media-publish`;

export enum MediaPublishStatus {
    Pending = 1,
    Posted = 2,
    Skipped = 3
}

/** Bit mask, same values as the API's MediaPublishPlatform. */
export const PUBLISH_PLATFORMS: { value: number; label: string; icon: string }[] = [
    { value: 1, label: 'Facebook', icon: 'pi pi-facebook' },
    { value: 2, label: 'Instagram', icon: 'pi pi-instagram' },
    { value: 4, label: 'YouTube', icon: 'pi pi-youtube' },
    { value: 8, label: 'TikTok', icon: 'pi pi-tiktok' },
    { value: 16, label: 'LinkedIn', icon: 'pi pi-linkedin' },
    { value: 32, label: 'Website', icon: 'pi pi-globe' }
];

/** Icon, tone and name of a post item's kind: 1 photo, 2 video, 3 design. */
export function publishKind(kind: number): { label: string; icon: string; tone: string } {
    return kind === 2
        ? { label: 'Video', icon: 'pi-video', tone: 'bg-rose-100 text-rose-600 dark:bg-rose-900/40' }
        : kind === 3
          ? { label: 'Design', icon: 'pi-palette', tone: 'bg-pink-100 text-pink-600 dark:bg-pink-900/40' }
          : { label: 'Photo', icon: 'pi-image', tone: 'bg-sky-100 text-sky-600 dark:bg-sky-900/40' };
}

/** One finished edit or design SEO has to post (or skip). kind: 1 photo, 2 video, 3 design. */
export interface MediaPublishItem {
    id: number;
    kind: number;
    title: string;
    outputLink: string | null;
    requestId: number | null;
    productId: number | null;
    workItemId: number | null;
    editorName: string | null;
    editedAt: number;
    status: MediaPublishStatus;
    platforms: number;
    /** platform value -> post URL */
    postLinks: Record<string, string>;
    note: string | null;
    handlerName: string | null;
    handledAt: number | null;
    /** Planned work only: "PI-745 · House 5, Road 3, Bashundhara" of the property chosen when it was marked done. */
    productLabel: string | null;
    /** Planned work only: the remark written when it was marked done. */
    editorNote: string | null;
}

export interface MediaPublishList {
    counts: { pending: number; posted: number; skipped: number };
    items: MediaPublishItem[];
}

/** SEO's "posts to publish" queue (api/media-publish). */
@Injectable({ providedIn: 'root' })
export class MediaPublishService {
    private http = inject(HttpClient);

    list(status: MediaPublishStatus, take = 50): Observable<ApiResponse<MediaPublishList>> {
        return this.http.get<ApiResponse<MediaPublishList>>(`${API}?status=${status}&take=${take}`);
    }

    markPosted(id: number, platforms: number, links: Record<string, string>, note: string | null): Observable<ApiResponse<{ id: number }>> {
        return this.http.post<ApiResponse<{ id: number }>>(`${API}/${id}/posted`, { platforms, links, note });
    }

    skip(id: number, reason: string): Observable<ApiResponse<{ id: number }>> {
        return this.http.post<ApiResponse<{ id: number }>>(`${API}/${id}/skip`, { reason });
    }

    reopen(id: number): Observable<ApiResponse<{ id: number }>> {
        return this.http.post<ApiResponse<{ id: number }>>(`${API}/${id}/reopen`, {});
    }
}
