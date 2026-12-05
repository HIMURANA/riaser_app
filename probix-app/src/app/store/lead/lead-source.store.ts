import { signalStore, withState, withMethods, withComputed, patchState } from '@ngrx/signals';
import { computed, inject } from '@angular/core';

import { environment } from '@/environments/environment';
import { HttpClient } from '@angular/common/http';
import { ApiResponse } from '../master/master.interface';
import { LeadSource } from '@/lead-management/models/lead.model';

const API_BASE = environment.apiBaseUrl;

interface LeadSourceState {
    LeadSources: LeadSource[] | [];
    loading: boolean;
    errorMessage: string | undefined;
}

const initialState: LeadSourceState = {
    LeadSources: [],
    loading: false,
    errorMessage: undefined
};

export const LeadSourceStore = signalStore(
    { providedIn: 'root' },
    withState(initialState),

    withMethods((store) => {
        const http = inject(HttpClient);
        const apiUrl = `${API_BASE}/leadSource`;

        return {
            set(data: LeadSource[]) {
                try {
                    if (!data || typeof data !== 'object') {
                        throw new Error('Invalid data.');
                    }
                    // Update state
                    patchState(store, {
                        LeadSources: data
                    });
                } catch (error: any) {
                    patchState(store, {
                        errorMessage: error?.message ?? 'Failed to set lead source.'
                    });
                }
            },

            load() {
                try {
                    patchState(store, { loading: true });
                    http.get<ApiResponse<LeadSource[]>>(apiUrl).subscribe({
                        next: (response: ApiResponse<LeadSource[]>) => {
                            if (response.success) {
                                patchState(store, { LeadSources: response.data });
                            }

                            patchState(store, { loading: false });
                        },
                        error: (error: Error) => patchState(store, { loading: false, errorMessage: error.message })
                    });
                } catch (error: any) {
                    // Send error into store
                    patchState(store, {
                        loading: false,
                        errorMessage: error?.message ?? 'Failed to load'
                    });
                }
            }
        };
    }),

    withComputed((store) => ({
        leadSources: computed(() => store.LeadSources() ?? []),
        leadSourceCount: computed(() => store.LeadSources()?.length ?? 0)
    }))
);
