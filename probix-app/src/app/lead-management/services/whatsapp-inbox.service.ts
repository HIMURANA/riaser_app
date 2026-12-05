import { ELocalStorageKeys } from '@/auth/services/auth.service';
import { environment } from '@/environments/environment';
import { WhatsAppConversation, WhatsAppConversationList, WhatsAppLiveMessage, WhatsAppMessagePage, WhatsAppSendResult } from '@/lead-management/models/whatsapp-inbox.model';
import { ApiResponse } from '@/store/master/master.interface';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { LocalStorageService, SessionStorageService } from 'ngx-webstorage';
import { Observable, Subject } from 'rxjs';

const API_BASE = environment.apiBaseUrl;

/** REST + live (SignalR) access to the WhatsApp staff inbox. */
@Injectable({ providedIn: 'root' })
export class WhatsAppInboxService {
    private http = inject(HttpClient);
    private local = inject(LocalStorageService);
    private session = inject(SessionStorageService);
    private url = `${API_BASE}/whatsapp/inbox`;

    private hub?: signalR.HubConnection;

    private messageSubject = new Subject<WhatsAppLiveMessage>();
    private conversationSubject = new Subject<WhatsAppConversation>();
    /** A message arrived or was sent (either direction). */
    message$ = this.messageSubject.asObservable();
    /** A conversation's flags changed (read / bot paused). */
    conversation$ = this.conversationSubject.asObservable();

    conversations(search: string, unreadOnly: boolean): Observable<WhatsAppConversationList> {
        let params = new HttpParams();
        if (search.trim()) params = params.set('search', search.trim());
        if (unreadOnly) params = params.set('unreadOnly', true);
        return this.http.get<WhatsAppConversationList>(`${this.url}/conversations`, { params });
    }

    messages(id: number, before?: number): Observable<WhatsAppMessagePage> {
        let params = new HttpParams();
        if (before != null) params = params.set('before', before);
        return this.http.get<WhatsAppMessagePage>(`${this.url}/conversations/${id}/messages`, { params });
    }

    send(id: number, text: string): Observable<WhatsAppSendResult> {
        return this.http.post<WhatsAppSendResult>(`${this.url}/conversations/${id}/send`, { text });
    }

    markRead(id: number): Observable<ApiResponse<WhatsAppConversation>> {
        return this.http.post<ApiResponse<WhatsAppConversation>>(`${this.url}/conversations/${id}/read`, {});
    }

    setBotPaused(id: number, paused: boolean): Observable<ApiResponse<WhatsAppConversation>> {
        return this.http.post<ApiResponse<WhatsAppConversation>>(`${this.url}/conversations/${id}/bot`, { paused });
    }

    /** Opens the live connection once; safe to call again. */
    connect() {
        if (environment.demo) return; // the hub is unmasked, so demo sessions never open it
        if (!this.hub) {
            this.hub = new signalR.HubConnectionBuilder()
                .withUrl(`${API_BASE}/whatsappinboxhub`, { accessTokenFactory: () => this.token() })
                .withAutomaticReconnect([0, 2000, 5000, 10000])
                .build();
            this.hub.on('whatsappinbox:message', (e: WhatsAppLiveMessage) => this.messageSubject.next(e));
            this.hub.on('whatsappinbox:conversation', (c: WhatsAppConversation) => this.conversationSubject.next(c));
        }
        if (this.hub.state !== signalR.HubConnectionState.Disconnected) return;
        this.hub.start().catch(() => setTimeout(() => this.connect(), 3000));
    }

    disconnect() {
        void this.hub?.stop();
    }

    private token(): string {
        return this.local.retrieve(ELocalStorageKeys.AUTH_TOKEN) ?? this.session.retrieve(ELocalStorageKeys.AUTH_TOKEN) ?? '';
    }
}
