import { Component, EventEmitter, inject, OnInit, Output, signal, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Table, TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { RippleModule } from 'primeng/ripple';
import { ToastModule } from 'primeng/toast';
import { ToolbarModule } from 'primeng/toolbar';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { DialogModule } from 'primeng/dialog';
import { InputIconModule } from 'primeng/inputicon';
import { IconFieldModule } from 'primeng/iconfield';
import { MasterService, DeveloperCompany } from '@/pages/service/master.service';
import { MasterDataStore } from '@/store/master/master-data.store';

interface Column {
    field: string;
    header: string;
    customExportHeader?: string;
}

interface ExportColumn {
    title: string;
    dataKey: string;
}

@Component({
    selector: 'app-developer-company',
    standalone: true,
    imports: [CommonModule, TableModule, FormsModule, ButtonModule, RippleModule, ToastModule, ToolbarModule, InputTextModule, TextareaModule, DialogModule, InputIconModule, IconFieldModule],
    template: `
        <div>
            <div class="card">
                <p-toolbar styleClass="mb-6">
                    <ng-template #start>
                        <p-button label="New" icon="pi pi-plus" severity="secondary" class="mr-2" (onClick)="openNew()" />
                        <p-button severity="secondary" label="Delete" icon="pi pi-trash" (onClick)="confirmDeleteSelected()" [disabled]="!selectedCompanies || !selectedCompanies.length" />
                    </ng-template>

                    <ng-template #end>
                        <p-button label="Export" icon="pi pi-upload" severity="secondary" (onClick)="exportCSV()" />
                    </ng-template>
                </p-toolbar>

                <p-table
                    #dt
                    [value]="companies()"
                    [rows]="10"
                    [columns]="cols"
                    [paginator]="true"
                    [globalFilterFields]="['name', 'nameBn', 'NameBn']"
                    [tableStyle]="{ 'min-width': '75rem' }"
                    [(selection)]="selectedCompanies"
                    [rowHover]="true"
                    dataKey="id"
                    currentPageReportTemplate="Showing {first} to {last} of {totalRecords} entries"
                    [showCurrentPageReport]="true"
                    [rowsPerPageOptions]="[10, 20, 30]"
                >
                    <ng-template #caption>
                        <div class="flex items-center justify-between">
                            <h5 class="m-0">Manage Developer Companies</h5>
                            <p-iconfield>
                                <p-inputicon styleClass="pi pi-search" />
                                <input pInputText type="text" (input)="onGlobalFilter(dt, $event)" placeholder="Search..." />
                            </p-iconfield>
                        </div>
                    </ng-template>
                    <ng-template #header>
                        <tr>
                            <th style="width: 3rem">
                                <p-tableHeaderCheckbox />
                            </th>
                            <th pSortableColumn="name" style="min-width:16rem">
                                Name
                                <p-sortIcon field="name" />
                            </th>
                            <th pSortableColumn="nameBn" style="min-width:16rem">
                                Name (BN)
                                <p-sortIcon field="nameBn" />
                            </th>
                            <th style="min-width: 12rem"></th>
                        </tr>
                    </ng-template>
                    <ng-template #body let-company>
                        <tr>
                            <td style="width: 3rem">
                                <p-tableCheckbox [value]="company" />
                            </td>
                            <td style="min-width: 16rem">{{ company.name }}</td>
                            <td style="min-width: 16rem">{{ company.nameBn }}</td>
                            <td>
                                <p-button icon="pi pi-pencil" class="mr-2" [rounded]="true" [outlined]="true" (onClick)="editCompany(company)" />
                                <p-button icon="pi pi-trash" severity="danger" [rounded]="true" [outlined]="true" (onClick)="confirmDeleteCompany(company)" />
                            </td>
                        </tr>
                    </ng-template>
                </p-table>
            </div>

            <p-dialog [(visible)]="companyDialog" [style]="{ width: '450px' }" header="Company Details" [modal]="true">
                <ng-template #content>
                    <div class="flex flex-col gap-6">
                        <div>
                            <label for="name" class="block font-bold mb-3">Name</label>
                            <input type="text" pInputText id="name" [(ngModel)]="company.name" required autofocus fluid />
                            <small class="text-red-500" *ngIf="submitted && !company.name">Name is required.</small>
                        </div>
                        <div>
                            <label for="nameBn" class="block font-bold mb-3">Name (BN)</label>
                            <input type="text" pInputText id="nameBn" [(ngModel)]="company.nameBn" required fluid />
                            <small class="text-red-500" *ngIf="submitted && !company.nameBn">Name (BN) is required.</small>
                        </div>
                    </div>
                </ng-template>

                <ng-template #footer>
                    <p-button label="Cancel" icon="pi pi-times" text (onClick)="hideDialog()" />
                    <p-button label="Save" icon="pi pi-check" (onClick)="saveCompany()" />
                </ng-template>
            </p-dialog>

            <p-dialog [(visible)]="deleteCompanyDialog" [style]="{ width: '450px' }" header="Confirm" [modal]="true">
                <div class="flex items-center gap-4">
                    <i class="pi pi-exclamation-triangle !text-3xl"></i>
                    <span *ngIf="company"
                        >Are you sure you want to delete <b>{{ company.name }}</b
                        >?</span
                    >
                </div>
                <ng-template #footer>
                    <p-button label="No" icon="pi pi-times" text (onClick)="deleteCompanyDialog = false" />
                    <p-button label="Yes" icon="pi pi-check" (onClick)="deleteCompany()" />
                </ng-template>
            </p-dialog>

            <p-dialog [(visible)]="deleteCompaniesDialog" [style]="{ width: '450px' }" header="Confirm" [modal]="true">
                <div class="flex items-center gap-4">
                    <i class="pi pi-exclamation-triangle !text-3xl"></i>
                    <span>Are you sure you want to delete the selected companies?</span>
                </div>
                <ng-template #footer>
                    <p-button label="No" icon="pi pi-times" text (onClick)="deleteCompaniesDialog = false" />
                    <p-button label="Yes" icon="pi pi-check" text (onClick)="deleteSelectedCompanies()" />
                </ng-template>
            </p-dialog>
        </div>
    `,
    providers: [MessageService, ConfirmationService]
})
export class DeveloperCompanyComponent implements OnInit {
    companyDialog: boolean = false;
    deleteCompanyDialog: boolean = false;
    deleteCompaniesDialog: boolean = false;

    companies = signal<DeveloperCompany[]>([]);
    company: DeveloperCompany = {};
    selectedCompanies: DeveloperCompany[] | null = null;

    @Output() onSave = new EventEmitter<void>();
    submitted: boolean = false;
    cols!: Column[];
    exportColumns!: ExportColumn[];

    @ViewChild('dt') dt!: Table;

    private masterDataStore = inject(MasterDataStore);

    constructor(
        private masterService: MasterService,
        private messageService: MessageService
    ) {}

    ngOnInit() {
        this.loadData();

        this.cols = [
            { field: 'name', header: 'Name' },
            { field: 'nameBn', header: 'Name (BN)' }
        ];

        this.exportColumns = this.cols.map((col) => ({
            title: col.header,
            dataKey: col.field
        }));
    }

    loadData() {
        this.masterService.getDeveloperCompanies().subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    const mappedData = res.data.map((d: any) => ({
                        ...d,
                        nameBn: d.nameBn || d.NameBn || d.name_bn
                    }));
                    this.companies.set(mappedData);
                } else {
                    this.companies.set([]);
                }
            },
            error: (err) => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load data', life: 3000 });
            }
        });
    }

    exportCSV() {
        this.dt.exportCSV();
    }

    onGlobalFilter(table: Table, event: Event) {
        table.filterGlobal((event.target as HTMLInputElement).value, 'contains');
    }

    openNew() {
        this.company = {};
        this.submitted = false;
        this.companyDialog = true;
    }

    editCompany(company: DeveloperCompany) {
        this.company = { ...company };
        this.companyDialog = true;
    }

    confirmDeleteCompany(company: DeveloperCompany) {
        this.company = company;
        this.deleteCompanyDialog = true;
    }

    confirmDeleteSelected() {
        this.deleteCompaniesDialog = true;
    }

    deleteSelectedCompanies() {
        // Implement batch delete if API supports it, otherwise loop
        if (!this.selectedCompanies || this.selectedCompanies.length === 0) return;

        let deletedCount = 0;
        this.selectedCompanies.forEach((comp) => {
            if (comp.id) {
                this.masterService.deleteDeveloperCompany(comp.id).subscribe({
                    next: (res) => {
                        deletedCount++;
                        if (deletedCount === this.selectedCompanies?.length) {
                            this.loadData();
                            this.masterDataStore.refresh();
                            this.messageService.add({ severity: 'success', summary: 'Successful', detail: 'Companies Deleted', life: 3000 });
                            this.deleteCompaniesDialog = false;
                            this.selectedCompanies = null;
                        }
                    }
                });
            }
        });
    }

    hideDialog() {
        this.companyDialog = false;
        this.submitted = false;
    }

    deleteCompany() {
        if (this.company.id) {
            this.masterService.deleteDeveloperCompany(this.company.id).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.loadData();
                        this.masterDataStore.refresh();
                        this.messageService.add({ severity: 'success', summary: 'Successful', detail: 'Company Deleted', life: 3000 });
                    }
                    this.deleteCompanyDialog = false;
                    this.company = {};
                },
                error: (err) => {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete company', life: 3000 });
                }
            });
        }
    }

    saveCompany() {
        this.submitted = true;

        if (this.company.name?.trim() && this.company.nameBn?.trim()) {
            // Map the payload defensively to ensure the backend maps the property successfully
            const payload: any = { ...this.company };
            payload.name_bn = this.company.nameBn;
            payload.NameBn = this.company.nameBn;
            payload.nameBn = this.company.nameBn;

            if (this.company.id) {
                this.masterService.updateDeveloperCompany(payload).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.loadData();
                            this.masterDataStore.refresh();
                            this.onSave.emit();
                            this.messageService.add({ severity: 'success', summary: 'Successful', detail: 'Company Updated', life: 3000 });
                        }
                        this.companyDialog = false;
                        this.company = {};
                    },
                    error: (err) => {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to update company', life: 3000 });
                    }
                });
            } else {
                this.masterService.addDeveloperCompany(payload).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.loadData();
                            this.masterDataStore.refresh();
                            this.onSave.emit();
                            this.messageService.add({ severity: 'success', summary: 'Successful', detail: 'Company Created', life: 3000 });
                        }
                        this.companyDialog = false;
                        this.company = {};
                    },
                    error: (err) => {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to create company', life: 3000 });
                    }
                });
            }
        }
    }
}
