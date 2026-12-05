import { HttpErrorResponse, HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { LocalStorageService, SessionStorageService } from 'ngx-webstorage';

import { ELocalStorageKeys } from '@/auth/services/auth.service';
import { catchError, delay, of, retry, throwError, timer } from 'rxjs';

import { environment } from '@/environments/environment';

/**
 * Read-only demo guard (active only in the `demo` build, see environment.demo.ts).
 * - Any write (POST/PUT/PATCH/DELETE) is NOT sent to the server: the user sees a friendly notice and the
 *   caller receives a fake `success` so dialogs/flows can be explored end to end. The server also rejects
 *   every demo-token write, so this is purely UX.
 * - A 401 means the 3-day access ended / was revoked: clear the session and show the "demo ended" screen.
 */
export const demoInterceptor: HttpInterceptorFn = (req, next) => {
    if (!environment.demo) return next(req);

    const isRead = ['GET', 'HEAD', 'OPTIONS'].includes(req.method);
    const isRedeem = req.url.includes('/demo/redeem');

    if (!isRead && !isRedeem) {
        inject(MessageService).add({
            severity: 'info',
            summary: 'Demo mode',
            detail: 'This is a read-only live demo. Nothing was saved or sent.',
            life: 4500
        });
        return of(new HttpResponse({ status: 200, body: { success: true, data: null, message: 'Demo mode: nothing was saved.' } })).pipe(delay(350));
    }

    const router = inject(Router);
    const local = inject(LocalStorageService);
    const session = inject(SessionStorageService);

    // Reads (and the redeem call) retry on a temporary proxy/origin hiccup (network error, 502/503/504) before giving up.
    return next(req).pipe(
        retry({
            count: 3,
            delay: (err: HttpErrorResponse, attempt: number) => ([0, 502, 503, 504].includes(err.status) ? timer(500 * attempt) : throwError(() => err))
        }),
        catchError((err: HttpErrorResponse) => {
            const hadToken = !!(local.retrieve(ELocalStorageKeys.AUTH_TOKEN) ?? session.retrieve(ELocalStorageKeys.AUTH_TOKEN));
            if (err.status === 401 && !isRedeem && hadToken) {
                local.clear();
                session.clear();
                router.navigate(['/auth/demo'], { queryParams: { expired: 1 } });
            }
            return throwError(() => err);
        })
    );
};
