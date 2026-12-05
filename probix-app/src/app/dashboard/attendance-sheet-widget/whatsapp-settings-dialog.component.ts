import { Component, signal, inject, OnInit, Output, EventEmitter, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { SelectModule } from 'primeng/select';
import { ButtonModule } from 'primeng/button';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { WhatsAppReportConfig } from './attendance-report.service';

@Component({
    selector: 'app-whatsapp-settings-dialog',
    standalone: true,
    imports: [CommonModule, FormsModule, DialogModule, InputTextModule, ToggleSwitchModule, SelectModule, ButtonModule, ToastModule],
    providers: [MessageService],
    template: `
        <p-toast position="top-right" />
        <p-dialog [(visible)]="visible" [modal]="true" [closable]="true" [draggable]="false" [resizable]="false" header="WhatsApp Report Settings" styleClass="wa-settings-dialog" [style]="{ width: '560px', maxWidth: '95vw' }" (onHide)="onClose()">
            <!-- dialog content here - a beautiful form -->
            <div class="wa-form">
                <!-- Loading skeleton -->
                @if (isLoading()) {
                    <div class="wa-loading">
                        <i class="pi pi-spin pi-spinner wa-spinner"></i>
                        <span>Loading settings...</span>
                    </div>
                } @else {
                    <!-- Section: Company Identity -->
                    <div class="wa-section">
                        <div class="wa-section-header">
                            <div class="wa-section-icon company-icon"><i class="pi pi-building"></i></div>
                            <div>
                                <h4 class="wa-section-title">Company Identity</h4>
                                <span class="wa-section-desc">Appears in PDF header and WhatsApp messages</span>
                            </div>
                        </div>
                        <div class="wa-grid">
                            <div class="wa-field">
                                <label class="wa-label">Company Name</label>
                                <input pInputText [(ngModel)]="form.companyName" placeholder="e.g. Property Index Ltd" class="wa-input" />
                            </div>
                            <div class="wa-field">
                                <label class="wa-label">Company Logo URL <span class="wa-optional">(optional)</span></label>
                                <input pInputText [(ngModel)]="form.companyLogoUrl" placeholder="https://...logo.png" class="wa-input" />
                            </div>
                        </div>
                    </div>

                    <!-- Section: WhatsApp Numbers -->
                    <div class="wa-section">
                        <div class="wa-section-header">
                            <div class="wa-section-icon wa-icon"><i class="pi pi-comments"></i></div>
                            <div>
                                <h4 class="wa-section-title">WhatsApp Recipients</h4>
                                <span class="wa-section-desc">Numbers must include country code (e.g. +8801XXXXXXXXX)</span>
                            </div>
                        </div>
                        <div class="wa-grid">
                            <div class="wa-field">
                                <label class="wa-label">MD Number</label>
                                <div class="wa-input-wrap">
                                    <span class="wa-prefix"><i class="pi pi-phone"></i></span>
                                    <input pInputText [(ngModel)]="form.mdWhatsAppNumber" placeholder="+8801XXXXXXXXX" class="wa-input wa-prefixed" />
                                </div>
                            </div>
                            <div class="wa-field">
                                <label class="wa-label">Chairman Number</label>
                                <div class="wa-input-wrap">
                                    <span class="wa-prefix"><i class="pi pi-phone"></i></span>
                                    <input pInputText [(ngModel)]="form.chairmanWhatsAppNumber" placeholder="+8801XXXXXXXXX" class="wa-input wa-prefixed" />
                                </div>
                            </div>
                        </div>
                        <div class="wa-field">
                            <label class="wa-label">Additional Numbers <span class="wa-optional">(comma-separated)</span></label>
                            <input pInputText [(ngModel)]="form.additionalNumbers" placeholder="+8801XXXXXXXXX, +8801XXXXXXXXX" class="wa-input" />
                        </div>
                    </div>

                    <!-- Section: Schedule -->
                    <div class="wa-section">
                        <div class="wa-section-header">
                            <div class="wa-section-icon sched-icon"><i class="pi pi-clock"></i></div>
                            <div>
                                <h4 class="wa-section-title">Schedule</h4>
                                <span class="wa-section-desc">Daily auto-send time (24h)</span>
                            </div>
                        </div>
                        <div class="wa-grid">
                            <div class="wa-field">
                                <label class="wa-label">Send Time</label>
                                <p-select [(ngModel)]="form.reportTimeHour" [options]="hourOptions" optionLabel="label" optionValue="value" class="wa-select" placeholder="Select hour" />
                            </div>
                            <div class="wa-field">
                                <label class="wa-label">Auto-Send Enabled</label>
                                <div class="wa-toggle-row">
                                    <p-toggleswitch [(ngModel)]="form.reportEnabled" />
                                    <span class="wa-toggle-label" [class.enabled]="form.reportEnabled">
                                        {{ form.reportEnabled ? 'Enabled — report sends automatically' : 'Disabled' }}
                                    </span>
                                </div>
                            </div>
                        </div>
                    </div>

                    <!-- UltraMsg notice -->
                    <div class="wa-notice">
                        <i class="pi pi-info-circle"></i>
                        <span>WhatsApp delivery requires <strong>UltraMsg API</strong> credentials configured in server settings (<code>appsettings.json</code>).</span>
                    </div>
                }
            </div>

            <ng-template #footer>
                <div class="wa-footer">
                    <button class="wa-btn-cancel" (click)="onClose()">Cancel</button>
                    <button class="wa-btn-save" (click)="save()" [disabled]="isSaving()">
                        @if (isSaving()) {
                            <i class="pi pi-spin pi-spinner"></i> Saving...
                        } @else {
                            <i class="pi pi-check"></i> Save Settings
                        }
                    </button>
                </div>
            </ng-template>
        </p-dialog>
    `,
    styles: [
        `
            :host ::ng-deep .wa-settings-dialog .p-dialog-header {
                background: linear-gradient(135deg, #1e293b 0%, #334155 100%);
                color: white;
                border-radius: 12px 12px 0 0;
                padding: 1.25rem 1.5rem;
            }
            :host ::ng-deep .wa-settings-dialog .p-dialog-header .p-dialog-title {
                font-size: 1rem;
                font-weight: 700;
                letter-spacing: -0.01em;
            }
            :host ::ng-deep .wa-settings-dialog .p-dialog-header .p-dialog-header-icon {
                color: #94a3b8;
            }
            :host ::ng-deep .wa-settings-dialog .p-dialog-header .p-dialog-header-icon:hover {
                color: white;
                background: rgba(255, 255, 255, 0.1);
            }
            :host ::ng-deep .wa-settings-dialog .p-dialog-content {
                padding: 0;
                border-radius: 0 0 12px 12px;
            }
            .wa-form {
                padding: 0;
            }
            .wa-loading {
                display: flex;
                align-items: center;
                gap: 10px;
                padding: 2rem;
                color: #64748b;
                justify-content: center;
            }
            .wa-spinner {
                font-size: 1.2rem;
            }
            .wa-section {
                padding: 1.25rem 1.5rem;
                border-bottom: 1px solid #f1f5f9;
            }
            .wa-section:last-of-type {
                border-bottom: none;
            }
            .wa-section-header {
                display: flex;
                align-items: flex-start;
                gap: 12px;
                margin-bottom: 1rem;
            }
            .wa-section-icon {
                width: 36px;
                height: 36px;
                border-radius: 8px;
                display: flex;
                align-items: center;
                justify-content: center;
                font-size: 16px;
                flex-shrink: 0;
            }
            .company-icon {
                background: #ede9fe;
                color: #7c3aed;
            }
            .wa-icon {
                background: #dcfce7;
                color: #16a34a;
            }
            .sched-icon {
                background: #dbeafe;
                color: #2563eb;
            }
            .wa-section-title {
                margin: 0;
                font-size: 0.875rem;
                font-weight: 700;
                color: #1e293b;
            }
            .wa-section-desc {
                font-size: 0.75rem;
                color: #64748b;
            }
            .wa-grid {
                display: grid;
                grid-template-columns: 1fr 1fr;
                gap: 1rem;
                margin-bottom: 0.75rem;
            }
            .wa-field {
                display: flex;
                flex-direction: column;
                gap: 6px;
                margin-bottom: 0;
            }
            .wa-label {
                font-size: 0.78rem;
                font-weight: 600;
                color: #475569;
            }
            .wa-optional {
                font-weight: 400;
                color: #94a3b8;
                font-size: 0.72rem;
            }
            .wa-input {
                width: 100%;
                font-size: 0.85rem;
            }
            .wa-input-wrap {
                position: relative;
                display: flex;
                align-items: center;
            }
            .wa-prefix {
                position: absolute;
                left: 10px;
                color: #64748b;
                font-size: 0.8rem;
                z-index: 1;
            }
            .wa-prefixed {
                padding-left: 30px !important;
            }
            .wa-select {
                width: 100%;
            }
            .wa-toggle-row {
                display: flex;
                align-items: center;
                gap: 10px;
                padding-top: 4px;
            }
            .wa-toggle-label {
                font-size: 0.78rem;
                color: #94a3b8;
            }
            .wa-toggle-label.enabled {
                color: #16a34a;
                font-weight: 600;
            }
            .wa-notice {
                margin: 0 1.5rem 1.25rem;
                background: #eff6ff;
                border: 1px solid #bfdbfe;
                border-radius: 8px;
                padding: 10px 14px;
                display: flex;
                align-items: flex-start;
                gap: 8px;
                font-size: 0.78rem;
                color: #1d4ed8;
            }
            .wa-notice i {
                margin-top: 1px;
                flex-shrink: 0;
            }
            .wa-notice code {
                background: #dbeafe;
                padding: 1px 5px;
                border-radius: 4px;
                font-size: 0.72rem;
            }
            .wa-footer {
                display: flex;
                justify-content: flex-end;
                gap: 10px;
                padding: 1rem 1.5rem;
                border-top: 1px solid #f1f5f9;
            }
            .wa-btn-cancel {
                padding: 8px 18px;
                border-radius: 8px;
                border: 1.5px solid #e2e8f0;
                background: white;
                color: #64748b;
                font-size: 0.85rem;
                font-weight: 600;
                cursor: pointer;
                transition: all 0.15s;
            }
            .wa-btn-cancel:hover {
                background: #f8fafc;
                border-color: #cbd5e1;
            }
            .wa-btn-save {
                padding: 8px 22px;
                border-radius: 8px;
                border: none;
                background: linear-gradient(135deg, #6366f1, #8b5cf6);
                color: white;
                font-size: 0.85rem;
                font-weight: 600;
                cursor: pointer;
                display: flex;
                align-items: center;
                gap: 6px;
                transition: all 0.15s;
                box-shadow: 0 2px 8px rgba(99, 102, 241, 0.35);
            }
            .wa-btn-save:hover:not(:disabled) {
                transform: translateY(-1px);
                box-shadow: 0 4px 14px rgba(99, 102, 241, 0.45);
            }
            .wa-btn-save:disabled {
                opacity: 0.6;
                cursor: not-allowed;
            }
            @media (max-width: 520px) {
                .wa-grid {
                    grid-template-columns: 1fr;
                }
            }
        `
    ]
})
export class WhatsAppSettingsDialogComponent implements OnInit {
    @Input() visible = false;
    @Output() visibleChange = new EventEmitter<boolean>();
    @Output() saved = new EventEmitter<WhatsAppReportConfig>();

    private timeClockService = inject(TimeClockService);
    private messageService = inject(MessageService);

    isLoading = signal(true);
    isSaving = signal(false);

    form: WhatsAppReportConfig = {
        companyName: 'ProBix HR',
        companyLogoUrl: '',
        mdWhatsAppNumber: '',
        chairmanWhatsAppNumber: '',
        additionalNumbers: '',
        reportEnabled: true,
        reportTimeHour: 10
    };

    hourOptions = Array.from({ length: 18 }, (_, i) => ({
        value: i + 6,
        label: new Date(0, 0, 0, i + 6).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', hour12: true })
    }));

    ngOnInit(): void {
        this.loadSettings();
    }

    loadSettings(): void {
        this.isLoading.set(true);
        this.timeClockService.getWhatsAppReportSettings().subscribe({
            next: (res) => {
                if (res?.success && res?.data) {
                    const d = res.data;
                    this.form = {
                        companyName: d.companyName ?? 'ProBix HR',
                        companyLogoUrl: d.companyLogoUrl ?? '',
                        mdWhatsAppNumber: d.mdWhatsAppNumber ?? '',
                        chairmanWhatsAppNumber: d.chairmanWhatsAppNumber ?? '',
                        additionalNumbers: d.additionalNumbers ?? '',
                        reportEnabled: d.reportEnabled ?? true,
                        reportTimeHour: d.reportTimeHour ?? 10
                    };
                }
                this.isLoading.set(false);
            },
            error: () => this.isLoading.set(false)
        });
    }

    save(): void {
        this.isSaving.set(true);
        this.timeClockService
            .updateWhatsAppReportSettings({
                company_name: this.form.companyName,
                company_logo_url: this.form.companyLogoUrl,
                md_whatsapp_number: this.form.mdWhatsAppNumber,
                chairman_whatsapp_number: this.form.chairmanWhatsAppNumber,
                additional_numbers: this.form.additionalNumbers,
                report_enabled: this.form.reportEnabled,
                report_time_hour: this.form.reportTimeHour
            })
            .subscribe({
                next: (res) => {
                    this.isSaving.set(false);
                    if (res?.success) {
                        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'WhatsApp report settings saved successfully!' });
                        this.saved.emit({ ...this.form });
                        setTimeout(() => this.onClose(), 1200);
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: res?.message ?? 'Failed to save settings' });
                    }
                },
                error: () => {
                    this.isSaving.set(false);
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save settings' });
                }
            });
    }

    onClose(): void {
        this.visible = false;
        this.visibleChange.emit(false);
    }
}
