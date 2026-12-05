import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';

import { environment } from '@/environments/environment';
import { demoName } from '@/environments/demo-brand';
import { AuthService } from '@/auth/services/auth.service';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { LocalStorageService, SessionStorageService } from 'ngx-webstorage';

type DemoEntryState = 'loading' | 'invalid' | 'expired' | 'ended' | 'unavailable';

/**
 * Entry point of the read-only HR demo (demo build only). The Leonis HR landing page embeds
 * `/demo-app/auth/demo?token=<approval token>`; this page exchanges the token for a short-lived,
 * read-only session and drops the visitor on the dashboard.
 */
@Component({
    selector: 'app-demo-entry',
    standalone: true,
    template: `
        <div class="flex items-center justify-center min-h-screen p-6" style="background: #f8fafc;">
            <div class="text-center" style="max-width: 420px;">
                @if (state() === 'loading') {
                    <div class="layout-preloader-container" style="position: static;"><div class="layout-preloader"><span></span></div></div>
                    <p class="mt-4 text-surface-600">Preparing your live demo…</p>
                } @else {
                    <div style="width: 64px; height: 64px; border-radius: 16px; background: #10b981; color: #fff; font-size: 2rem; font-weight: 800; display: flex; align-items: center; justify-content: center; margin: 0 auto 1rem;">L</div>
                    <h2 style="font-size: 1.4rem; font-weight: 700; margin-bottom: 0.5rem;">{{ title() }}</h2>
                    <p class="text-surface-600" style="margin-bottom: 1.25rem;">{{ message() }}</p>
                    <a href="/demo" target="_top" style="display: inline-block; background: #10b981; color: #fff; padding: 0.65rem 1.4rem; border-radius: 10px; font-weight: 600; text-decoration: none;">Request a new demo</a>
                }
            </div>
        </div>
    `
})
export class DemoEntry implements OnInit {
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private http = inject(HttpClient);
    private authService = inject(AuthService);
    private menuStore = inject(MenuStore);
    private userRoleStore = inject(UserRoleStore);
    private usersStore = inject(UsersStore);
    private local = inject(LocalStorageService);
    private session = inject(SessionStorageService);

    state = signal<DemoEntryState>('loading');
    title = signal('');
    message = signal('');

    ngOnInit(): void {
        if (!environment.demo) {
            this.router.navigate(['/auth/login']);
            return;
        }

        const q = this.route.snapshot.queryParamMap;

        if (q.get('ended')) return this.show('ended', 'Demo session ended', `Thanks for exploring ${demoName}. You can request another demo anytime.`);
        if (q.get('expired')) return this.show('expired', 'Your demo access has ended', 'Demo access is valid for 3 days. Request a new demo to continue exploring.');

        const token = q.get('token');
        if (!token) return this.show('invalid', 'Demo link missing', 'Please open the demo using the link we sent you.');

        // Drop any previous session first: a stale token must never ride along with the redeem call.
        this.local.clear();
        this.session.clear();

        this.http.post<any>(`${environment.apiBaseUrl}/demo/redeem`, { token }).subscribe({
            next: (res) => {
                if (!res?.success || !res.data?.token) {
                    return this.show('invalid', 'Demo link not valid', res?.message ?? 'This demo link is invalid or has expired.');
                }

                this.authService.authenticateSuccess(res.data.token, true);
                this.menuStore.set(res.data.menus);
                if (res.data.userRoles) this.userRoleStore.set(res.data.userRoles);
                this.usersStore.load();

                this.notifyParent('ready');
                this.router.navigate(['/']);
            },
            error: (err) =>
                err?.status === 401
                    ? this.show('invalid', 'Demo link not valid', err?.error?.message ?? 'This demo link is invalid or has expired.')
                    : this.show('unavailable', 'Demo temporarily unavailable', 'We could not reach the demo service. Please try again in a moment.')
        });
    }

    private show(state: DemoEntryState, title: string, message: string): void {
        this.state.set(state);
        this.title.set(title);
        this.message.set(message);
        this.notifyParent(state);
    }

    /** Lets the Leonis HR landing page (same origin) react, e.g. forget a dead token. */
    private notifyParent(type: string): void {
        try {
            if (window.parent !== window) window.parent.postMessage({ source: 'leonis-demo', type }, window.location.origin);
        } catch {
            /* not embedded */
        }
    }
}
