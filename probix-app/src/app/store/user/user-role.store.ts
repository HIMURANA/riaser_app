import { signalStore, withState, withMethods, withComputed, patchState } from '@ngrx/signals';
import { computed, inject } from '@angular/core';
import { UserRoles } from '@/auth/auth.model';

import { environment } from '@/environments/environment';
import { HttpClient } from '@angular/common/http';
import { ApiResponse } from '../master/master.interface';
import { ELocalStorageKeys } from '@/auth/services/auth.service';

const API_BASE = environment.apiBaseUrl;

interface UserRoleState {
    userRoles: UserRoles | null;
    loading: boolean;
    errorMessage: string | undefined;
}

const initialState: UserRoleState = {
    userRoles: null,
    loading: false,
    errorMessage: undefined
};

export const UserRoleStore = signalStore(
    { providedIn: 'root' },
    withState(initialState),

    withMethods((store) => {
        const http = inject(HttpClient);
        const apiUrl = (path: string) => `${API_BASE}/auth/${path}`;

        return {
            set(data: UserRoles) {
                try {
                    if (!data || typeof data !== 'object') {
                        throw new Error('Invalid UserRoles data.');
                    }

                    // Update state
                    patchState(store, {
                        userRoles: data
                    });

                    // Persist to storage
                    localStorage.setItem(ELocalStorageKeys.USER_ROLES, JSON.stringify(data));
                } catch (error: any) {
                    patchState(store, {
                        errorMessage: error?.message ?? 'Failed to set user roles.'
                    });
                }
            },

            load() {
                try {
                    patchState(store, { loading: true });

                    const stored = localStorage.getItem(ELocalStorageKeys.USER_ROLES);

                    if (!stored) {
                        http.get<ApiResponse<UserRoles>>(apiUrl('roles')).subscribe({
                            next: (response: ApiResponse<UserRoles>) => {
                                if (response.success) {
                                    localStorage.setItem(ELocalStorageKeys.USER_ROLES, JSON.stringify(response.data));
                                    patchState(store, { userRoles: response.data });
                                }

                                patchState(store, { loading: false });
                            },
                            error: (error: Error) => patchState(store, { loading: false, errorMessage: error.message })
                        });

                        return;
                    }

                    // Safely parse JSON
                    const parsed: UserRoles = JSON.parse(stored);

                    patchState(store, {
                        userRoles: parsed,
                        loading: false
                    });
                } catch (error: any) {
                    // Send error into store
                    patchState(store, {
                        loading: false,
                        errorMessage: error?.message ?? 'Failed to load user roles from storage.'
                    });
                }
            },

            clear() {
                try {
                    // Reset state
                    patchState(store, {
                        userRoles: null,
                        errorMessage: undefined
                    });

                    // Remove persisted data
                    localStorage.removeItem(ELocalStorageKeys.USER_ROLES);
                } catch (error: any) {
                    patchState(store, {
                        errorMessage: error?.message ?? 'Failed to clear user roles.'
                    });
                }
            }
        };
    }),

    withComputed((store) => ({
        roles: computed(() => store.userRoles()?.roles ?? []),
        user: computed(() => store.userRoles()?.user ?? null),
        rolesCount: computed(() => store.userRoles()?.roles?.length ?? 0)
    }))
);
