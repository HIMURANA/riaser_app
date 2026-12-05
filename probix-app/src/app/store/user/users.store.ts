import { signalStore, withState, withMethods, withComputed, patchState } from '@ngrx/signals';
import { computed, inject } from '@angular/core';
import { UserRoles } from '@/auth/auth.model';

import { environment } from '@/environments/environment';
import { HttpClient } from '@angular/common/http';
import { ApiResponse } from '../master/master.interface';
import { ELocalStorageKeys } from '@/auth/services/auth.service';

const API_BASE = environment.apiBaseUrl;

interface UsersState {
    users: UserRoles[] | [];
    loading: boolean;
    errorMessage: string | undefined;
}

const initialState: UsersState = {
    users: [],
    loading: false,
    errorMessage: undefined
};

export const UsersStore = signalStore(
    { providedIn: 'root' },
    withState(initialState),

    withMethods((store) => {
        const http = inject(HttpClient);
        const apiUrl = (path: string) => `${API_BASE}/user/${path}`;

        return {
            set(data: UserRoles[]) {
                try {
                    if (!data || typeof data !== 'object') {
                        throw new Error('Invalid User data.');
                    }

                    // Update state
                    patchState(store, {
                        users: data
                    });

                    // Persist to storage
                    localStorage.setItem(ELocalStorageKeys.USERS, JSON.stringify(data));
                } catch (error: any) {
                    patchState(store, {
                        errorMessage: error?.message ?? 'Failed to set users.'
                    });
                }
            },

            load() {
                try {
                    patchState(store, { loading: true });

                    const stored = localStorage.getItem(ELocalStorageKeys.USERS);

                    if (!stored) {
                        http.get<ApiResponse<UserRoles[]>>(apiUrl('list')).subscribe({
                            next: (response: ApiResponse<UserRoles[]>) => {
                                if (response.success) {
                                    localStorage.setItem(ELocalStorageKeys.USERS, JSON.stringify(response.data));
                                    patchState(store, { users: response.data });
                                }

                                patchState(store, { loading: false });
                            },
                            error: (error: Error) => patchState(store, { loading: false, errorMessage: error.message })
                        });

                        return;
                    }

                    // Safely parse JSON
                    const parsed: UserRoles[] = JSON.parse(stored);

                    patchState(store, {
                        users: parsed,
                        loading: false
                    });
                } catch (error: any) {
                    // Send error into store
                    patchState(store, {
                        loading: false,
                        errorMessage: error?.message ?? 'Failed to load users from storage.'
                    });
                }
            },

            clear() {
                try {
                    // Reset state
                    patchState(store, {
                        users: [],
                        errorMessage: undefined
                    });

                    // Remove persisted data
                    localStorage.removeItem(ELocalStorageKeys.USERS);
                } catch (error: any) {
                    patchState(store, {
                        errorMessage: error?.message ?? 'Failed to clear users.'
                    });
                }
            }
        };
    }),

    withComputed((store) => ({
        users: computed(() => store.users() ?? []),
        userCount: computed(() => store.users()?.length ?? 0)
    }))
);
