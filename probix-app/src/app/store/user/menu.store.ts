import { computed, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { signalStore, withState, withMethods, withComputed, patchState } from '@ngrx/signals';

import { environment } from '@/environments/environment';
import { ELocalStorageKeys } from '@/auth/services/auth.service';
import { ApiResponse } from '../master/master.interface';
import { DataScope, FlatMenuPermission, LEAD_STAGE_KEYS, PermissionType, PRODUCT_STEP_KEYS, PURPOSE_KEYS } from '@/core/models/permission.model';
import { IMenu } from '@/auth/auth.model';

const API_BASE = environment.apiBaseUrl;

interface MenuState {
    menus: IMenu[] | null;
    loading: boolean;
    errorMessage?: string;
    /** role id -> user pools of that role (GET api/Role/pools); used to filter user lists by pool instead of department / level */
    rolePools: Record<string, string[]> | null;
}

const initialState: MenuState = {
    menus: null,
    loading: false,
    errorMessage: undefined,
    rolePools: null
};

/** Whether the menu was re-read from the server since the app started. */
let refreshedThisSession = false;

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

        const refreshMenus = (): void => {
            refreshedThisSession = true;
            http.get<ApiResponse<IMenu[]>>(apiUrl('menus')).subscribe({
                next: (res) => {
                    if (!res.success || !res.data) return;
                    patchState(store, { menus: res.data });
                    localStorage.setItem(ELocalStorageKeys.MENUS, JSON.stringify(res.data));
                },
                error: () => undefined
            });
        };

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
                    // The copy saved at sign-in may be stale (Role Permission changed since): fetch once per app start.
                    if (!refreshedThisSession) refreshMenus();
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

            /** Re-reads the menu and permission flags of the selected role from the server; keeps the current copy on failure. */
            refresh() {
                refreshMenus();
            },

            // 🔹 CLEAR MENUS
            clear() {
                patchState(store, { menus: null, rolePools: null });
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
            },

            /** Rows the selected role sees for a feature; null = no read access (unless requireRead is false: features gated by another key). */
            dataScope(contentKey: string, requireRead = true): DataScope | null {
                const menu = (store.menus() ?? []).flatMap((g) => g.menus).find((m) => m.content_key === contentKey);
                if (!menu) return requireRead ? null : 'all';
                if (requireRead && !menu.is_read) return null;
                return menu.data_scope ?? 'all';
            },

            /** The selected role works in this business line (purpose value '1' Sell, '2' Rent, '3' Land). */
            allowsPurpose(purpose: string | number | null | undefined): boolean {
                const key = purpose == null ? undefined : PURPOSE_KEYS[String(purpose)];
                return !!key && !!flatMenus().find((m) => m.content_key === key && m.is_read);
            },
            /** Purpose values ('1' | '2' | '3') the selected role works in, in order. */
            allowedPurposes(): string[] {
                return Object.keys(PURPOSE_KEYS).filter((p) => !!flatMenus().find((m) => m.content_key === PURPOSE_KEYS[p] && m.is_read));
            },
            /** The role may move a lead to this stage (LeadActivityStatus value). */
            canMoveLead(status: number | null | undefined): boolean {
                const key = status == null ? undefined : LEAD_STAGE_KEYS[status];
                return !!key && !!flatMenus().find((m) => m.content_key === key && m.is_write);
            },
            /** The role may set this product onboarding step (ProductOnboardStatus value). */
            canSetProductStep(status: number | null | undefined): boolean {
                const key = status == null ? undefined : PRODUCT_STEP_KEYS[status];
                return !!key && !!flatMenus().find((m) => m.content_key === key && m.is_write);
            },
            /** The selected role belongs to a user pool (e.g. AccessKeyEnum.PoolSalesAdvisor). */
            inPool(poolKey: string): boolean {
                return !!flatMenus().find((m) => m.content_key === poolKey && m.is_read);
            },

            /** Load which pools each role belongs to (once per session; call again after role permissions change). */
            loadRolePools(force = false) {
                if (store.rolePools() && !force) return;
                http.get<ApiResponse<Record<string, string[]>>>(`${API_BASE}/Role/pools`).subscribe({
                    next: (res) => patchState(store, { rolePools: res.success ? res.data : {} }),
                    error: () => patchState(store, { rolePools: {} })
                });
            },

            /** Whether a role (by id) is in a pool. False until loadRolePools() has answered. */
            roleInPool(roleId: number | null | undefined, poolKey: string): boolean {
                if (roleId == null) return false;
                return (store.rolePools()?.[String(roleId)] ?? []).includes(poolKey);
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
