import { MasterService } from '@/pages/service/master.service';
import { MasterDataStore } from '@/store/master/master-data.store';
import { ApiResponse, Area, City } from '@/store/master/master.interface';
import { Observable } from 'rxjs';
import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { Table, TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { ToolbarModule } from 'primeng/toolbar';

/** Form model of the add/edit dialog. */
interface AreaForm {
    id?: number;
    name: string;
    nameBn: string;
    serialNo: number | null;
    cityId: number | null;
}

const EMPTY: AreaForm = { name: '', nameBn: '', serialNo: null, cityId: null };

/** Master Settings > Area: add, edit and delete areas (same layout as Developer Company). */
@Component({
    selector: 'app-area',
    standalone: true,
    imports: [CommonModule, FormsModule, TableModule, ButtonModule, ToastModule, ToolbarModule, InputTextModule, InputNumberModule, SelectModule, DialogModule, InputIconModule, IconFieldModule],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <p-toolbar styleClass="mb-6">
                <ng-template #start>
                    <p-button label="New" icon="pi pi-plus" severity="secondary" class="mr-2" (onClick)="openNew()" />
                    <p-select [options]="cities()" optionLabel="name" optionValue="id" [ngModel]="cityFilter()" (ngModelChange)="cityFilter.set($event)" [showClear]="true" [filter]="true" filterBy="name" placeholder="All cities" appendTo="body" />
                </ng-template>
                <ng-template #end>
                    <p-button label="Export" icon="pi pi-upload" severity="secondary" (onClick)="dt.exportCSV()" />
                </ng-template>
            </p-toolbar>

            <p-table
                #dt
                [value]="visibleAreas()"
                [rows]="10"
                [paginator]="true"
                [loading]="loading()"
                [globalFilterFields]="['name', 'nameBn']"
                [tableStyle]="{ 'min-width': '60rem' }"
                [rowHover]="true"
                dataKey="id"
                currentPageReportTemplate="Showing {first} to {last} of {totalRecords} entries"
                [showCurrentPageReport]="true"
                [rowsPerPageOptions]="[10, 20, 50]"
            >
                <ng-template #caption>
                    <div class="flex items-center justify-between">
                        <h5 class="m-0">Manage Areas</h5>
                        <p-iconfield>
                            <p-inputicon styleClass="pi pi-search" />
                            <input pInputText type="text" (input)="dt.filterGlobal($any($event.target).value, 'contains')" placeholder="Search..." />
                        </p-iconfield>
                    </div>
                </ng-template>
                <ng-template #header>
                    <tr>
                        <th pSortableColumn="serialNo" style="width: 7rem">Serial <p-sortIcon field="serialNo" /></th>
                        <th pSortableColumn="name" style="min-width: 14rem">Name <p-sortIcon field="name" /></th>
                        <th pSortableColumn="nameBn" style="min-width: 14rem">Name (BN) <p-sortIcon field="nameBn" /></th>
                        <th style="min-width: 12rem">City</th>
                        <th style="min-width: 10rem"></th>
                    </tr>
                </ng-template>
                <ng-template #body let-area>
                    <tr>
                        <td>{{ area.serialNo }}</td>
                        <td>{{ area.name }}</td>
                        <td>{{ area.nameBn }}</td>
                        <td>{{ cityName(area.cityId) }}</td>
                        <td>
                            <p-button icon="pi pi-pencil" class="mr-2" [rounded]="true" [outlined]="true" ariaLabel="Edit area" (onClick)="edit(area)" />
                            <p-button icon="pi pi-trash" severity="danger" [rounded]="true" [outlined]="true" ariaLabel="Delete area" (onClick)="askDelete(area)" />
                        </td>
                    </tr>
                </ng-template>
                <ng-template #emptymessage>
                    <tr>
                        <td colspan="5" class="text-center py-6 text-muted-color">No areas found.</td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <p-dialog [(visible)]="dialogOpen" [style]="{ width: '450px' }" header="Area Details" [modal]="true">
            <ng-template #content>
                <div class="flex flex-col gap-6">
                    <div>
                        <label class="block font-bold mb-3">City</label>
                        <p-select [options]="cities()" optionLabel="name" optionValue="id" [(ngModel)]="form.cityId" [filter]="true" filterBy="name" placeholder="Select city" appendTo="body" fluid />
                        @if (submitted && !form.cityId) { <small class="text-red-500">City is required.</small> }
                    </div>
                    <div>
                        <label for="areaName" class="block font-bold mb-3">Name</label>
                        <input type="text" pInputText id="areaName" [(ngModel)]="form.name" maxlength="255" autofocus fluid />
                        @if (submitted && !form.name.trim()) { <small class="text-red-500">Name is required.</small> }
                    </div>
                    <div>
                        <label for="areaNameBn" class="block font-bold mb-3">Name (BN)</label>
                        <input type="text" pInputText id="areaNameBn" [(ngModel)]="form.nameBn" maxlength="255" fluid />
                        @if (submitted && !form.nameBn.trim()) { <small class="text-red-500">Name (BN) is required.</small> }
                    </div>
                    <div>
                        <label for="areaSerial" class="block font-bold mb-3">Serial No</label>
                        <p-inputnumber inputId="areaSerial" [(ngModel)]="form.serialNo" [min]="0" [useGrouping]="false" fluid />
                        <small class="text-muted-color">Lower numbers are listed first. Leave empty to put it last.</small>
                    </div>
                </div>
            </ng-template>
            <ng-template #footer>
                <p-button label="Cancel" icon="pi pi-times" text (onClick)="dialogOpen = false" />
                <p-button label="Save" icon="pi pi-check" [loading]="saving()" (onClick)="save()" />
            </ng-template>
        </p-dialog>

        <p-dialog [(visible)]="deleteOpen" [style]="{ width: '450px' }" header="Confirm" [modal]="true">
            <div class="flex items-center gap-4">
                <i class="pi pi-exclamation-triangle !text-3xl"></i>
                <span>Are you sure you want to delete <b>{{ toDelete?.name }}</b>?</span>
            </div>
            <ng-template #footer>
                <p-button label="No" icon="pi pi-times" text (onClick)="deleteOpen = false" />
                <p-button label="Yes" icon="pi pi-check" [loading]="saving()" (onClick)="remove()" />
            </ng-template>
        </p-dialog>
    `
})
export class AreaComponent implements OnInit {
    private masterService = inject(MasterService);
    private messageService = inject(MessageService);
    private masterDataStore = inject(MasterDataStore);

    areas = signal<Area[]>([]);
    cities = signal<City[]>([]);
    cityFilter = signal<number | null>(null);
    loading = signal(false);
    saving = signal(false);

    visibleAreas = computed(() => {
        const city = this.cityFilter();
        const list = city == null ? this.areas() : this.areas().filter((a) => a.cityId === city);
        return [...list].sort((a, b) => a.serialNo - b.serialNo || a.name.localeCompare(b.name));
    });

    dialogOpen = false;
    deleteOpen = false;
    submitted = false;
    form: AreaForm = { ...EMPTY };
    toDelete: Area | null = null;

    ngOnInit() {
        this.masterService.getCities().subscribe({ next: (res) => this.cities.set(res.success ? res.data : []) });
        this.load();
    }

    cityName(id: number): string {
        return this.cities().find((c) => c.id === id)?.name ?? '—';
    }

    load() {
        this.loading.set(true);
        this.masterService.getAreas().subscribe({
            next: (res) => {
                this.areas.set(res.success ? res.data : []);
                this.loading.set(false);
            },
            error: () => {
                this.loading.set(false);
                this.toast('error', 'Error', 'Failed to load areas');
            }
        });
    }

    openNew() {
        this.form = { ...EMPTY, cityId: this.cityFilter() };
        this.submitted = false;
        this.dialogOpen = true;
    }

    edit(area: Area) {
        this.form = { id: area.id, name: area.name, nameBn: area.nameBn, serialNo: area.serialNo, cityId: area.cityId };
        this.submitted = false;
        this.dialogOpen = true;
    }

    askDelete(area: Area) {
        this.toDelete = area;
        this.deleteOpen = true;
    }

    save() {
        this.submitted = true;
        const f = this.form;
        if (!f.name.trim() || !f.nameBn.trim() || !f.cityId || this.saving()) return;

        const payload = { name: f.name.trim(), name_bn: f.nameBn.trim(), serial_no: f.serialNo ?? this.nextSerial(f.cityId), city_id: f.cityId };
        this.saving.set(true);
        const request$: Observable<ApiResponse<unknown>> = f.id ? this.masterService.updateArea({ ...payload, id: f.id }) : this.masterService.addArea(payload);
        request$.subscribe({
            next: (res) => {
                this.saving.set(false);
                if (!res.success) return this.toast('error', 'Not saved', res.message ?? 'Could not save the area');
                this.dialogOpen = false;
                this.afterChange(f.id ? 'Area updated' : 'Area created');
            },
            error: (err) => {
                this.saving.set(false);
                this.toast('error', 'Error', err.error?.message ?? 'Failed to save the area');
            }
        });
    }

    remove() {
        if (!this.toDelete || this.saving()) return;
        this.saving.set(true);
        this.masterService.deleteArea(this.toDelete.id).subscribe({
            next: (res) => {
                this.saving.set(false);
                this.deleteOpen = false;
                if (!res.success) return this.toast('error', 'Cannot delete', res.message ?? 'Could not delete the area');
                this.afterChange('Area deleted');
            },
            error: (err) => {
                this.saving.set(false);
                this.deleteOpen = false;
                this.toast('error', 'Error', err.error?.message ?? 'Failed to delete the area');
            }
        });
    }

    /** One past the highest serial in the city, so a new area goes last. */
    private nextSerial(cityId: number): number {
        return this.areas().filter((a) => a.cityId === cityId).reduce((max, a) => Math.max(max, a.serialNo), 0) + 1;
    }

    private afterChange(message: string) {
        this.load();
        this.masterDataStore.refresh();
        this.toast('success', 'Successful', message);
    }

    private toast(severity: 'success' | 'error', summary: string, detail: string) {
        this.messageService.add({ severity, summary, detail, life: 4000 });
    }
}
