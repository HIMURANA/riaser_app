import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { LocalStorageService, SessionStorageService } from 'ngx-webstorage';

import { ELocalStorageKeys } from '@/auth/services/auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
    const localStorage = inject(LocalStorageService);
    const sessionStorage = inject(SessionStorageService);

    const token: string | null = localStorage.retrieve(ELocalStorageKeys.AUTH_TOKEN) ?? sessionStorage.retrieve(ELocalStorageKeys.AUTH_TOKEN);

    if (token) {
        req = req.clone({
            setHeaders: {
                Authorization: `Bearer ${token}`
            }
        });
    }

    return next(req);
};
