import { inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { CanActivateChildFn, Router } from '@angular/router';
import { Observable, of } from 'rxjs';
import { catchError, map, shareReplay } from 'rxjs/operators';

import { environment } from '@/environments/environment';
import { MenuStore } from '@/store/user/menu.store';
import { ApiResponse } from '@/store/master/master.interface';

/** Routes of all menu screens (GET api/Role/screen-routes), fetched once per page load. */
let screenRoutes$: Observable<string[]> | null = null;

const clean = (url: string): string => url.split(/[?#;]/)[0].replace(/^\/+|\/+$/g, '').toLowerCase();
const covers = (route: string, path: string): boolean => path === route || path.startsWith(route + '/');

/**
 * Route-level permission check, driven only by menu permissions (no role ids / departments):
 * a URL that belongs to a menu screen opens only when the selected role can see that screen ("See" in Role Permission).
 * URLs that are not a menu screen (dashboard, profile, detail pages without their own menu row) are left to the page,
 * and the API still enforces every permission on its own.
 */
export const PermissionGuard: CanActivateChildFn = (_route, state) => {
    const http = inject(HttpClient);
    const router = inject(Router);
    const menuStore = inject(MenuStore);

    screenRoutes$ ??= http.get<ApiResponse<string[]>>(`${environment.apiBaseUrl}/Role/screen-routes`).pipe(
        map((res) => (res.success ? (res.data ?? []).map(clean).filter((r) => r.length > 0) : [])),
        catchError(() => {
            screenRoutes$ = null; // try again on the next navigation
            return of<string[]>([]);
        }),
        shareReplay(1)
    );

    return screenRoutes$.pipe(
        map((routes) => {
            const path = clean(state.url);
            // The most specific screen this URL belongs to; none = not a menu screen.
            const screen = routes.filter((r) => covers(r, path)).sort((a, b) => b.length - a.length)[0];
            if (!screen) return true;

            if (!menuStore.menus()?.length) menuStore.load(); // from localStorage after a reload
            const menus = menuStore.menus();
            if (!menus?.length) return true; // menus not known yet: let the page (and the API) decide rather than lock the user out

            const readable = menus.flatMap((g) => g.menus).filter((m) => m.is_read && m.router_link).map((m) => clean(m.router_link));
            return readable.includes(screen) ? true : router.createUrlTree(['/notfound']);
        })
    );
};
