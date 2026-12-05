import { inject, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { signalStore, withState, withComputed, withMethods, patchState } from '@ngrx/signals';

import { environment } from '@/environments/environment';
import { ApiResponse, MasterData, MasterDataState } from './master.interface';

const API_BASE = environment.apiBaseUrl;

export const initialState: MasterDataState = {
    items: {
        areas: [],
        branches: [],
        cities: [],
        departments: [],
        developerCompanies: [],
        measurementUnits: [],
        zones: [],
        propertyTypes: [],
        retrievedAt: 0,
        version: undefined
    },
    loading: false,
    errorMessage: undefined
};

export const MasterDataStore = signalStore(
    { providedIn: 'root' },

    withState<MasterDataState>(initialState),

    withComputed((store) => ({
        totalAreas: computed(() => store.items.areas.length),
        totalBranches: computed(() => store.items.branches.length),
        totalDepartments: computed(() => store.items.departments.length),
        isLoading: computed(() => store.loading)
    })),

    withMethods((store) => {
        const http = inject(HttpClient);

        const patchItems = (partialItems: Partial<MasterData>) => {
            patchState(store, {
                items: { ...store.items(), ...partialItems }
            });
        };

        const apiUrl = (path: string) => `${API_BASE}/${path}`;

        return {
            loadAll() {
                patchState(store, { loading: true });
                http.get<MasterData>(apiUrl('masterdata/init')).subscribe({
                    next: (data: MasterData) => patchState(store, { items: data, loading: false }),
                    error: (error: Error) => patchState(store, { loading: false, errorMessage: error.message })
                });
            },

            refresh() {
                this.loadAll();
            },

            addEntity<Entity extends { id: number }>(key: keyof MasterData, entity: Entity) {
                patchState(store, { loading: true });

                http.put<ApiResponse<Entity>>(apiUrl(key as string), entity).subscribe({
                    next: (response: ApiResponse<Entity>) => {
                        const currentArray = store.items[key]!();
                        if (Array.isArray(currentArray) && response.success) {
                            patchItems({
                                [key]: [...currentArray, response.data]
                            });

                            patchState(store, { loading: false });
                        }
                    },
                    error: (error: Error) => patchState(store, { loading: false, errorMessage: error.message })
                });
            },

            updateEntity<Entity extends { id: number }>(key: keyof MasterData, entity: Entity) {
                patchState(store, { loading: true });

                http.patch<ApiResponse<Entity>>(apiUrl(key as string), entity).subscribe({
                    next: (response: ApiResponse<Entity>) => {
                        const currentArray = store.items[key]!();
                        if (Array.isArray(currentArray) && response.success) {
                            patchItems({
                                [key]: currentArray.map((e) => (e.id === entity.id ? response.data : e))
                            });
                        }
                        patchState(store, { loading: false });
                    },
                    error: (error: Error) => patchState(store, { loading: false, errorMessage: error.message })
                });
            },

            deleteEntity<Entity extends { id: number }>(key: keyof MasterData, id: number) {
                patchState(store, { loading: true });

                http.delete<ApiResponse<Entity>>(apiUrl(`${key}/${id}`)).subscribe({
                    next: (response: ApiResponse<Entity>) => {
                        const currentArray = store.items[key]!();
                        if (Array.isArray(currentArray) && response.success) {
                            patchItems({
                                [key]: currentArray.filter((e) => e.id !== id)
                            });
                        }
                        patchState(store, { loading: false });
                    },
                    error: (error: Error) => patchState(store, { loading: false, errorMessage: error.message })
                });
            },

            loadAllRx: rxMethod(() => http.get<MasterData>(apiUrl('masterdata/init')))
        };
    })
);
