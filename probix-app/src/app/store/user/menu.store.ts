import { computed, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { signalStore, withState, withMethods, withComputed, patchState } from '@ngrx/signals';

import { environment } from '@/environments/environment';
import { ELocalStorageKeys } from '@/auth/services/auth.service';
import { ApiResponse } from '../master/master.interface';
import { FlatMenuPermission, PermissionType } from '@/core/models/permission.model';
import { IMenu } from '@/auth/auth.model';

const API_BASE = environment.apiBaseUrl;

interface MenuState {
    menus: IMenu[] | null;
    loading: boolean;
    errorMessage?: string;
}

const initialState: MenuState = {
    menus: null,
    loading: false,
    errorMessage: undefined
};

export const MenuStore = signalStore(
    { providedIn: 'root' },

    // ------------------------------------
    // STATE
    // ------------------------------------
    withState(initialState),

    // ------------------------------------
    // METHODS
    // ------------------------------------
    withMethods((store) => {
        const http = inject(HttpClient);
        const apiUrl = (path: string) => `${API_BASE}/auth/${path}`;

        const flatMenus = computed(() =>
            (store.menus() ?? []).flatMap((group) =>
                group.menus.map((menu) => ({
                    content_key: menu.content_key,
                    is_read: menu.is_read,
                    is_write: menu.is_write,
                    is_delete: menu.is_delete,
                    is_print: menu.is_print,
                    is_menu: menu.is_menu
                }))
            )
        );

        return {
            // 🔹 SET MENUS
            set(data: IMenu[]) {
                try {
                    patchState(store, { menus: data });
                    localStorage.setItem(ELocalStorageKeys.MENUS, JSON.stringify(data));
                } catch (e: any) {
                    patchState(store, { errorMessage: e?.message });
                }
            },

            // 🔹 LOAD MENUS
            load() {
                patchState(store, { loading: true });

                const stored = localStorage.getItem(ELocalStorageKeys.MENUS);

                if (stored) {
                    patchState(store, {
                        menus: JSON.parse(stored),
                        loading: false
                    });
                    return;
                }

                http.get<ApiResponse<IMenu[]>>(apiUrl('menus')).subscribe({
                    next: (res) => {
                        if (res.success) {
                            patchState(store, { menus: res.data });
                            localStorage.setItem(ELocalStorageKeys.MENUS, JSON.stringify(res.data));
                        }
                        patchState(store, { loading: false });
                    },
                    error: (err) =>
                        patchState(store, {
                            loading: false,
                            errorMessage: err.message
                        })
                });
            },

            // 🔹 CLEAR MENUS
            clear() {
                patchState(store, { menus: null });
                localStorage.removeItem(ELocalStorageKeys.MENUS);
            },

            // 🔹 GENERIC PERMISSION CHECK
            hasPermission(contentKey: string, type: PermissionType = 'read'): boolean {
                const menu = flatMenus().find((m) => m.content_key === contentKey);
                if (!menu) return false;

                switch (type) {
                    case 'read':
                        return menu.is_read;
                    case 'write':
                        return menu.is_write;
                    case 'delete':
                        return menu.is_delete;
                    case 'print':
                        return menu.is_print;
                    default:
                        return false;
                }
            },

            hasMenu(contentKey: string): boolean {
                return !!flatMenus().find((m) => m.content_key === contentKey && m.is_menu);
            }
        };
    }),

    // ------------------------------------
    // COMPUTED
    // ------------------------------------
    withComputed((store) => ({
        menus: computed(() => store.menus() ?? []),

        // 🔥 FLATTENED PERMISSION LIST
        flatMenus: computed<FlatMenuPermission[]>(() =>
            (store.menus() ?? []).flatMap((group) =>
                group.menus.map((menu) => ({
                    content_key: menu.content_key,
                    is_read: menu.is_read,
                    is_write: menu.is_write,
                    is_delete: menu.is_delete,
                    is_print: menu.is_print,
                    is_menu: menu.is_menu
                }))
            )
        ),

        menuCount: computed(() => store.menus()?.length ?? 0)
    }))
);
