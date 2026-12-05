import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { AppNotification } from '@/shared/models/notification.model';

const API_BASE = environment.apiBaseUrl;

@Injectable({ providedIn: 'root' })
export class NotificationService {
    constructor(private http: HttpClient) {}

    getNotifications(userId: number, unreadOnly = false, take = 50): Observable<{ success: boolean; data: AppNotification[] }> {
        return this.http.get<{ success: boolean; data: AppNotification[] }>(`${API_BASE}/Notification?userId=${userId}&unreadOnly=${unreadOnly}&take=${take}`);
    }

    getUnreadCount(userId: number): Observable<{ success: boolean; data: number }> {
        return this.http.get<{ success: boolean; data: number }>(`${API_BASE}/Notification/unread-count?userId=${userId}`);
    }

    markAsRead(id: number): Observable<{ success: boolean; data?: AppNotification }> {
        return this.http.put<{ success: boolean; data?: AppNotification }>(`${API_BASE}/Notification/${id}/read`, {});
    }

    markAllAsRead(userId: number): Observable<{ success: boolean; data?: number }> {
        return this.http.put<{ success: boolean; data?: number }>(`${API_BASE}/Notification/read-all?userId=${userId}`, {});
    }
}
