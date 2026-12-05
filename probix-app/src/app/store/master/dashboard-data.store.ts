import { signalStore, withState, withMethods, withComputed, patchState } from '@ngrx/signals';
import { computed, inject } from '@angular/core';
import { UserRoles } from '@/auth/auth.model';

import { environment } from '@/environments/environment';
import { HttpClient } from '@angular/common/http';
import { ApiResponse } from '../master/master.interface';
import { ELocalStorageKeys } from '@/auth/services/auth.service';

const API_BASE = environment.apiBaseUrl;

interface UsersState {
    data: any;
    loading: boolean;
    errorMessage: string | undefined;
}

const initialState: UsersState = {
    data: null,
    loading: false,
    errorMessage: undefined
};

export const DashboardStore = signalStore(
    { providedIn: 'root' },
    withState(initialState),

    withMethods((store) => {
        const http = inject(HttpClient);
        const apiUrl = (path: string) => `${API_BASE}/masterdata/${path}`;

        return {
            set(data: UserRoles[]) {
                try {
                    if (!data || typeof data !== 'object') {
                        throw new Error('Invalid  data.');
                    }

                    patchState(store, {
                        data: data
                    });
                } catch (error: any) {
                    patchState(store, {
                        errorMessage: error?.message ?? 'Failed to set dashboard data.'
                    });
                }
            },

            load() {
                try {
                    http.get<ApiResponse<any>>(apiUrl('dashboard')).subscribe({
                        next: (response: ApiResponse<any>) => {
                            console.log('response :', response);
                            if (response) {
                                localStorage.setItem(ELocalStorageKeys.DASHBOARD, JSON.stringify(response));
                                patchState(store, { data: response });
                            }

                            patchState(store, { loading: false });
                        },
                        error: (error: Error) => patchState(store, { loading: false, errorMessage: error.message })
                    });

                    return;
                } catch (error: any) {
                    // Send error into store
                    patchState(store, {
                        loading: false,
                        errorMessage: error?.message ?? 'Failed to load data from storage.'
                    });
                }
            },

            clear() {
                try {
                    // Reset state
                    patchState(store, {
                        data: null,
                        errorMessage: undefined
                    });

                    // Remove persisted data
                    localStorage.removeItem(ELocalStorageKeys.DASHBOARD);
                } catch (error: any) {
                    patchState(store, {
                        errorMessage: error?.message ?? 'Failed to clear data.'
                    });
                }
            }
        };
    }),

    withComputed((store) => ({
        data: computed(() => store.data() ?? null)
        // userCount: computed(() => store.users()?.length ?? 0),
    }))
);
