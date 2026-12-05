import { MasterService } from '@/pages/service/master.service';
import { MasterDataStore } from '@/store/master/master-data.store';
import { ApiResponse, Area, City, Zone } from '@/store/master/master.interface';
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
import { TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { ToolbarModule } from 'primeng/toolbar';

/** Form model of the add/edit dialog. */
interface ZoneForm {
    id?: number;
    name: string;
    nameBn: string;
    serialNo: number | null;
    areaId: number | null;
}

interface AreaOption {
    id: number;
    label: string;
}

const EMPTY: ZoneForm = { name: '', nameBn: '', serialNo: null, areaId: null };

/** Master Settings > Zone: add, edit and delete zones (blocks / sectors) of an area. Same layout as Developer Company. */
@Component({
    selector: 'app-zone',
    standalone: true,
    imports: [CommonModule, FormsModule, TableModule, ButtonModule, ToastModule, ToolbarModule, InputTextModule, InputNumberModule, SelectModule, DialogModule, InputIconModule, IconFieldModule],
    providers: [MessageService],
    template: `
        <p-toast />
        <div class="card">
            <p-toolbar styleClass="mb-6">
                <ng-template #start>
                    <p-button label="New" icon="pi pi-plus" severity="secondary" class="mr-2" (onClick)="openNew()" />
                    <p-select [options]="areaOptions()" optionLabel="label" optionValue="id" [ngModel]="areaFilter()" (ngModelChange)="areaFilter.set($event)" [showClear]="true" [filter]="true" filterBy="label" placeholder="All areas" appendTo="body" />
                </ng-template>
                <ng-template #end>
                    <p-button label="Export" icon="pi pi-upload" severity="secondary" (onClick)="dt.exportCSV()" />
                </ng-template>
            </p-toolbar>

            <p-table
                #dt
                [value]="visibleZones()"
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
                        <h5 class="m-0">Manage Zones</h5>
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
                        <th style="min-width: 14rem">Area</th>
                        <th style="min-width: 10rem"></th>
                    </tr>
                </ng-template>
                <ng-template #body let-zone>
                    <tr>
                        <td>{{ zone.serialNo }}</td>
                        <td>{{ zone.name }}</td>
                        <td>{{ zone.nameBn }}</td>
                        <td>{{ areaLabel(zone.areaId) }}</td>
                        <td>
                            <p-button icon="pi pi-pencil" class="mr-2" [rounded]="true" [outlined]="true" ariaLabel="Edit zone" (onClick)="edit(zone)" />
                            <p-button icon="pi pi-trash" severity="danger" [rounded]="true" [outlined]="true" ariaLabel="Delete zone" (onClick)="askDelete(zone)" />
                        </td>
                    </tr>
                </ng-template>
                <ng-template #emptymessage>
                    <tr>
                        <td colspan="5" class="text-center py-6 text-muted-color">No zones found.</td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <p-dialog [(visible)]="dialogOpen" [style]="{ width: '450px' }" header="Zone Details" [modal]="true">
            <ng-template #content>
                <div class="flex flex-col gap-6">
                    <div>
                        <label class="block font-bold mb-3">Area</label>
                        <p-select [options]="areaOptions()" optionLabel="label" optionValue="id" [(ngModel)]="form.areaId" [filter]="true" filterBy="label" placeholder="Select area" appendTo="body" fluid />
                        @if (submitted && !form.areaId) { <small class="text-red-500">Area is required.</small> }
                    </div>
                    <div>
                        <label for="zoneName" class="block font-bold mb-3">Name</label>
                        <input type="text" pInputText id="zoneName" [(ngModel)]="form.name" maxlength="255" autofocus fluid />
                        @if (submitted && !form.name.trim()) { <small class="text-red-500">Name is required.</small> }
                    </div>
                    <div>
                        <label for="zoneNameBn" class="block font-bold mb-3">Name (BN)</label>
                        <input type="text" pInputText id="zoneNameBn" [(ngModel)]="form.nameBn" maxlength="255" fluid />
                        @if (submitted && !form.nameBn.trim()) { <small class="text-red-500">Name (BN) is required.</small> }
                    </div>
                    <div>
                        <label for="zoneSerial" class="block font-bold mb-3">Serial No</label>
                        <p-inputnumber inputId="zoneSerial" [(ngModel)]="form.serialNo" [min]="0" [useGrouping]="false" fluid />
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
export class ZoneComponent implements OnInit {
    private masterService = inject(MasterService);
    private messageService = inject(MessageService);
    private masterDataStore = inject(MasterDataStore);

    zones = signal<Zone[]>([]);
    areas = signal<Area[]>([]);
    cities = signal<City[]>([]);
    areaFilter = signal<number | null>(null);
    loading = signal(false);
    saving = signal(false);

    /** "Uttara — Dhaka" so two areas with the same name in different cities can be told apart. */
    areaOptions = computed<AreaOption[]>(() =>
        [...this.areas()]
            .sort((a, b) => a.name.localeCompare(b.name))
            .map((a) => ({ id: a.id, label: `${a.name} — ${this.cities().find((c) => c.id === a.cityId)?.name ?? ''}` }))
    );

    visibleZones = computed(() => {
        const area = this.areaFilter();
        const list = area == null ? this.zones() : this.zones().filter((z) => z.areaId === area);
        return [...list].sort((a, b) => a.areaId - b.areaId || a.serialNo - b.serialNo || a.name.localeCompare(b.name));
    });

    dialogOpen = false;
    deleteOpen = false;
    submitted = false;
    form: ZoneForm = { ...EMPTY };
    toDelete: Zone | null = null;

    ngOnInit() {
        this.masterService.getCities().subscribe({ next: (res) => this.cities.set(res.success ? res.data : []) });
        this.masterService.getAreas().subscribe({ next: (res) => this.areas.set(res.success ? res.data : []) });
        this.load();
    }

    areaLabel(id: number): string {
        return this.areaOptions().find((a) => a.id === id)?.label ?? '—';
    }

    load() {
        this.loading.set(true);
        this.masterService.getZones().subscribe({
            next: (res) => {
                this.zones.set(res.success ? res.data : []);
                this.loading.set(false);
            },
            error: () => {
                this.loading.set(false);
                this.toast('error', 'Error', 'Failed to load zones');
            }
        });
    }

    openNew() {
        this.form = { ...EMPTY, areaId: this.areaFilter() };
        this.submitted = false;
        this.dialogOpen = true;
    }

    edit(zone: Zone) {
        this.form = { id: zone.id, name: zone.name, nameBn: zone.nameBn, serialNo: zone.serialNo, areaId: zone.areaId };
        this.submitted = false;
        this.dialogOpen = true;
    }

    askDelete(zone: Zone) {
        this.toDelete = zone;
        this.deleteOpen = true;
    }

    save() {
        this.submitted = true;
        const f = this.form;
        if (!f.name.trim() || !f.nameBn.trim() || !f.areaId || this.saving()) return;

        const payload = { name: f.name.trim(), name_bn: f.nameBn.trim(), serial_no: f.serialNo ?? this.nextSerial(f.areaId), area_id: f.areaId };
        this.saving.set(true);
        const request$: Observable<ApiResponse<unknown>> = f.id ? this.masterService.updateZone({ ...payload, id: f.id }) : this.masterService.addZone(payload);
        request$.subscribe({
            next: (res) => {
                this.saving.set(false);
                if (!res.success) return this.toast('error', 'Not saved', res.message ?? 'Could not save the zone');
                this.dialogOpen = false;
                this.afterChange(f.id ? 'Zone updated' : 'Zone created');
            },
            error: (err) => {
                this.saving.set(false);
                this.toast('error', 'Error', err.error?.message ?? 'Failed to save the zone');
            }
        });
    }

    remove() {
        if (!this.toDelete || this.saving()) return;
        this.saving.set(true);
        this.masterService.deleteZone(this.toDelete.id).subscribe({
            next: (res) => {
                this.saving.set(false);
                this.deleteOpen = false;
                if (!res.success) return this.toast('error', 'Cannot delete', res.message ?? 'Could not delete the zone');
                this.afterChange('Zone deleted');
            },
            error: (err) => {
                this.saving.set(false);
                this.deleteOpen = false;
                this.toast('error', 'Error', err.error?.message ?? 'Failed to delete the zone');
            }
        });
    }

    /** One past the highest serial in the area, so a new zone goes last. */
    private nextSerial(areaId: number): number {
        return this.zones().filter((z) => z.areaId === areaId).reduce((max, z) => Math.max(max, z.serialNo), 0) + 1;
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
