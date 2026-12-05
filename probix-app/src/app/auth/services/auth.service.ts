import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { RouterStateSnapshot } from '@angular/router';

import { Observable, of } from 'rxjs';
import { jwtDecode } from 'jwt-decode';

import { LocalStorageService, SessionStorageService } from 'ngx-webstorage';

import { environment } from '@/environments/environment';
import { AssignRoleRequest, LoginRequest, registerRequest, SelectRoleRequest } from '../auth.model';

export enum ELocalStorageKeys {
    MENUS = 'MENUS',
    SETTINGS = 'SETTINGS',
    USER_DATA = 'USER_DATA',
    USERS = 'USERS',
    DASHBOARD = 'DASHBOARD',
    SELECTED_ROLE = 'SELECTED_ROLE',
    AUTH_TOKEN = 'AUTH_TOKEN',
    REFRESH_TOKEN = 'REFRESH_TOKEN',
    LAST_ACTION_TIME = 'LAST_ACTION_TIME',
    LANGUAGE = 'LANGUAGE',
    USER_ROLES = 'USER_ROLES'
}

const API_BASE = environment.apiBaseUrl;

@Injectable({
    providedIn: 'root'
})
export class AuthService {
    apiUrl = (path: string) => `${API_BASE}/auth/${path}`;

    constructor(
        private http: HttpClient,
        private $localStorage: LocalStorageService,
        private $sessionStorage: SessionStorageService
    ) {}

    login(payload: LoginRequest): Observable<any> {
        return this.http.post(this.apiUrl('login'), payload);
    }

    register(payload: registerRequest): Observable<any> {
        return this.http.post(this.apiUrl('signup'), payload);
    }

    selectRole(payload: SelectRoleRequest): Observable<any> {
        return this.http.post(this.apiUrl('role/select'), payload);
    }

    assignRole(payload: AssignRoleRequest): Observable<any> {
        return this.http.post(this.apiUrl('role/assign'), payload);
    }

    sendOtp(phoneNumber: string, signature?: string): Observable<any> {
        return this.http.post(this.apiUrl('sendOtp'), { phoneNumber, signature });
    }

    verifyOtp(phoneNumber: string, otp: number): Observable<any> {
        return this.http.post(this.apiUrl('verifyOtp'), { phoneNumber, otp });
    }

    resetPassword(userPhone: string, newPassword: string, token: string): Observable<any> {
        return this.http.post(this.apiUrl('resetPassword'), { userPhone, newPassword, verifyToken: token });
    }

    changePasswordByAdmin(userId: number, newPassword: string): Observable<any> {
        return this.http.post(this.apiUrl('changePasswordByAdmin'), { userId, newPassword });
    }

    authenticateSuccess(jwt: string, rememberMe: boolean): void {
        if (rememberMe) {
            this.$localStorage.store(ELocalStorageKeys.AUTH_TOKEN, jwt);
            this.$sessionStorage.clear(ELocalStorageKeys.AUTH_TOKEN);
        } else {
            this.$sessionStorage.store(ELocalStorageKeys.AUTH_TOKEN, jwt);
            this.$localStorage.clear(ELocalStorageKeys.AUTH_TOKEN);
        }
    }

    getCurrentUserId(): number {
        const token = this.$localStorage.retrieve(ELocalStorageKeys.AUTH_TOKEN) || this.$sessionStorage.retrieve(ELocalStorageKeys.AUTH_TOKEN);

        if (!token) return 0;

        try {
            const decoded: any = jwtDecode(token);
            const candidates = [decoded?.sub, decoded?.user_id, decoded?.userId, decoded?.id, decoded?.uid, decoded?.UserId, decoded?.userID];

            for (const candidate of candidates) {
                if (typeof candidate === 'number' && Number.isFinite(candidate)) {
                    return candidate;
                }

                if (typeof candidate === 'string' && candidate.trim()) {
                    const parsed = Number(candidate);
                    if (!Number.isNaN(parsed)) {
                        return parsed;
                    }
                }
            }
        } catch {
            return 0;
        }

        return 0;
    }

    isLoggedIn(state: RouterStateSnapshot): Observable<boolean> {
        const token = this.$localStorage.retrieve(ELocalStorageKeys.AUTH_TOKEN) || this.$sessionStorage.retrieve(ELocalStorageKeys.AUTH_TOKEN);

        if (!token) return of(false);

        const isExpired = this.isTokenExpired(token);

        // ---------- CASE 1: AUTH ROUTES ----------
        // If URL starts with /auth → only check expired or not
        if (state.url.startsWith('/auth')) {
            return of(!isExpired);
        }

        // ---------- CASE 2: OTHER ROUTES ----------
        // Decode JWT
        const decoded: any = jwtDecode(token);

        const hasUserRoleId = !!decoded?.user_role_id;

        // Must have non-expired token + required claims
        const isValid = !isExpired && hasUserRoleId;

        return of(isValid);
    }

    private isTokenExpired(token: string): boolean {
        const decoded: any = jwtDecode(token);

        if (!decoded?.exp) return false;

        const now = Math.floor(Date.now() / 1000);
        return decoded.exp < now;
    }
}
