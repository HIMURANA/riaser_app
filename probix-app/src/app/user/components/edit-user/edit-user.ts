import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { InputTextModule } from 'primeng/inputtext';
import { DatePickerModule } from 'primeng/datepicker';
import { ButtonModule } from 'primeng/button';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { PasswordModule } from 'primeng/password';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { environment } from '@/environments/environment';
import { IUser } from '@/auth/auth.model';
import { UserRoleStore } from '@/store/user/user-role.store';

@Component({
    selector: 'app-edit-user',
    standalone: true,
    imports: [CommonModule, FormsModule, InputTextModule, DatePickerModule, ButtonModule, ToggleSwitchModule, ToastModule, PasswordModule],
    providers: [MessageService],
    styles: [
        `
            :host {
                display: block;
                overflow: hidden;
                border-radius: 12px;
            }
            .edit-user-header {
                background: linear-gradient(135deg, #10b981 0%, #059669 100%);
                padding: 1.5rem 1.25rem 1.25rem;
                position: relative;
            }
            .close-btn {
                position: absolute;
                top: 0.85rem;
                right: 0.85rem;
                width: 32px;
                height: 32px;
                border-radius: 50%;
                background: rgba(0, 0, 0, 0.25);
                border: 1px solid rgba(255, 255, 255, 0.4);
                color: #ffffff;
                display: flex;
                align-items: center;
                justify-content: center;
                cursor: pointer;
                z-index: 20;
                transition: all 0.2s ease;
                padding: 0;
                outline: none;
            }
            .close-btn:hover {
                background: rgba(0, 0, 0, 0.5);
                transform: scale(1.08);
            }
            .edit-user-avatar {
                width: 60px;
                height: 60px;
                border-radius: 50%;
                border: 3px solid rgba(255, 255, 255, 0.5);
                display: flex;
                align-items: center;
                justify-content: center;
                font-size: 1.5rem;
                font-weight: 700;
                color: #fff;
                background: rgba(255, 255, 255, 0.2);
                backdrop-filter: blur(8px);
                margin: 0 auto 0.5rem;
            }
            .edit-user-avatar img {
                width: 100%;
                height: 100%;
                border-radius: 50%;
                object-fit: cover;
            }
            .edit-user-name {
                color: #fff;
                font-size: 1.1rem;
                font-weight: 700;
                text-align: center;
                margin: 0;
            }
            .edit-user-email {
                color: rgba(255, 255, 255, 0.8);
                font-size: 0.75rem;
                text-align: center;
                margin: 0.15rem 0 0;
            }
            .form-body {
                padding: 1.25rem;
                background: #ffffff;
            }
            .form-section-label {
                font-size: 0.68rem;
                font-weight: 700;
                letter-spacing: 0.08em;
                text-transform: uppercase;
                color: #6b7280;
                margin-bottom: 0.6rem;
                display: flex;
                align-items: center;
                gap: 0.4rem;
            }
            .form-section-label::after {
                content: '';
                flex: 1;
                height: 1px;
                background: #e5e7eb;
            }
            .field-group {
                display: grid;
                gap: 0.75rem;
                margin-bottom: 0.9rem;
            }
            .field-group.two-col {
                grid-template-columns: 1fr 1fr;
            }
            @media (max-width: 480px) {
                .field-group.two-col {
                    grid-template-columns: 1fr;
                }
                .edit-user-header {
                    padding: 1rem 1rem 0.85rem;
                }
                .status-card {
                    flex-direction: column;
                    align-items: flex-start;
                    gap: 0.75rem;
                }
                .action-bar {
                    flex-direction: column-reverse;
                }
                .action-bar :deep(.p-button) {
                    width: 100%;
                }
            }
            .password-section {
                background: #fffbeb;
                border: 1px solid #fde68a;
                border-radius: 10px;
                padding: 0.75rem 1rem;
                margin-bottom: 0.9rem;
            }
            .password-section.success {
                background: #f0fdf4;
                border-color: #bbf7d0;
            }
            .field-item {
                display: flex;
                flex-direction: column;
                gap: 0.3rem;
            }
            .field-label {
                font-size: 0.78rem;
                font-weight: 600;
                color: #374151;
                display: flex;
                align-items: center;
                gap: 0.35rem;
            }
            .field-label i {
                color: #10b981;
                font-size: 0.72rem;
            }
            .status-card {
                display: flex;
                align-items: center;
                justify-content: space-between;
                background: #f9fafb;
                border: 1px solid #e5e7eb;
                border-radius: 10px;
                padding: 0.75rem 1rem;
                margin-bottom: 0.9rem;
                transition: all 0.2s ease;
            }
            .status-card.inactive {
                background: #fef2f2;
                border-color: #fecaca;
            }
            .status-indicator {
                width: 8px;
                height: 8px;
                border-radius: 50%;
                display: inline-block;
                margin-right: 0.4rem;
            }
            .status-indicator.active {
                background: #10b981;
                box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.2);
            }
            .status-indicator.inactive-dot {
                background: #ef4444;
                box-shadow: 0 0 0 3px rgba(239, 68, 68, 0.2);
            }
            .action-bar {
                display: flex;
                justify-content: flex-end;
                gap: 0.6rem;
                padding-top: 0.25rem;
            }
        `
    ],
    template: `
    <p-toast></p-toast>
    <div>
      <!-- Gradient Header -->
      <div class="edit-user-header">
        <button type="button" class="close-btn" (click)="ref.close()" title="Close">
          <i class="pi pi-times" style="font-size: 0.9rem;"></i>
        </button>
        <div class="edit-user-avatar">
          <img *ngIf="user.imgUrl" [src]="fullImgUrl" alt="Avatar" />
          <span *ngIf="!user.imgUrl">{{ user.name[0]?.toUpperCase() }}</span>
        </div>
        <p class="edit-user-name">{{ user.name }}</p>
        <p class="edit-user-email">{{ user.email }}</p>
        <!-- Roles Badges -->
        <div *ngIf="roles && roles.length > 0" style="display: flex; flex-wrap: wrap; justify-content: center; gap: 0.35rem; margin-top: 0.5rem;">
          <div *ngFor="let r of roles" style="background: rgba(255,255,255,0.2); backdrop-filter: blur(4px); border: 1px solid rgba(255,255,255,0.3); border-radius: 20px; padding: 0.15rem 0.55rem; color: #fff; font-size: 0.72rem; font-weight: 600; display: flex; align-items: center; gap: 0.25rem;">
            <span><i class="pi pi-briefcase" style="font-size: 0.68rem;"></i> {{ r.roleName }}</span>
            <span *ngIf="r.departmentName">· {{ r.departmentName }}</span>
            <span *ngIf="r.branchName" style="opacity: 0.9;">@ {{ r.branchName }}</span>
          </div>
        </div>
      </div>

      <!-- Form Body -->
      <div class="form-body">

        <!-- Personal Info Section -->
        <div class="form-section-label"><i class="pi pi-user"></i> Personal Info</div>

        <div class="field-group">
          <div class="field-item">
            <label class="field-label" for="eu-name"><i class="pi pi-id-card"></i> Full Name</label>
            <input pInputText id="eu-name" type="text" [(ngModel)]="editData.name" placeholder="Enter full name" style="width:100%" />
          </div>
        </div>

        <div class="field-group two-col">
          <div class="field-item">
            <label class="field-label" for="eu-dob"><i class="pi pi-calendar"></i> Date of Birth</label>
            <p-datepicker id="eu-dob" [(ngModel)]="editData.dob" dateFormat="dd/mm/yy" [showIcon]="true" appendTo="body" placeholder="Select DOB" styleClass="w-full"></p-datepicker>
          </div>
          <div class="field-item">
            <label class="field-label" for="eu-join"><i class="pi pi-briefcase"></i> Joining Date</label>
            <p-datepicker id="eu-join" [(ngModel)]="editData.joiningDate" dateFormat="dd/mm/yy" [showIcon]="true" appendTo="body" placeholder="Select date" styleClass="w-full"></p-datepicker>
          </div>
        </div>

        <!-- Contact Section -->
        <div class="form-section-label"><i class="pi pi-phone"></i> Contact</div>

        <div class="field-group two-col">
          <div class="field-item">
            <label class="field-label" for="eu-phone"><i class="pi pi-mobile"></i> Alt. Phone</label>
            <input pInputText id="eu-phone" type="text" [(ngModel)]="editData.alternativePhone" placeholder="+880..." style="width:100%" />
          </div>
          <div class="field-item">
            <label class="field-label" for="eu-addr"><i class="pi pi-map-marker"></i> Address</label>
            <input pInputText id="eu-addr" type="text" [(ngModel)]="editData.address" placeholder="Address..." style="width:100%" />
          </div>
        </div>

        <!-- Status Section -->
        <div class="form-section-label"><i class="pi pi-shield"></i> Account Status</div>

        <div class="status-card" [class.inactive]="!editData.isActive">
          <div style="display:flex; align-items:center; gap:0.6rem;">
            <span class="status-indicator" [class.active]="editData.isActive" [class.inactive-dot]="!editData.isActive"></span>
            <div>
              <div style="font-weight: 600; font-size: 0.85rem; color: #111827;">
                {{ editData.isActive ? 'Account Active' : 'Account Deactivated' }}
              </div>
              <div style="font-size: 0.72rem; color: #6b7280; margin-top: 0.1rem;">
                {{ editData.isActive ? 'User can log in and use the system.' : 'User is blocked from login and features.' }}
              </div>
            </div>
          </div>
          <p-toggleswitch [(ngModel)]="editData.isActive" [disabled]="isSelf"></p-toggleswitch>
        </div>

        <div *ngIf="isSelf" style="font-size: 0.72rem; color: #ef4444; margin-top: -0.6rem; margin-bottom: 0.75rem; text-align: right;">
          <i class="pi pi-exclamation-triangle"></i> You cannot deactivate your own account.
        </div>

        <!-- Password Reset Section -->
        <div class="form-section-label"><i class="pi pi-lock"></i> Password</div>

        <div class="password-section" [class.success]="passwordChanged">
          <div *ngIf="!passwordChanged" style="display: flex; flex-direction: column; gap: 0.6rem;">
            <div class="field-item">
              <label class="field-label" for="eu-pw"><i class="pi pi-key"></i> New Password</label>
              <p-password id="eu-pw" [(ngModel)]="resetPassword" [toggleMask]="true" [feedback]="true" placeholder="Enter new password" styleClass="w-full" inputStyleClass="w-full"></p-password>
            </div>
            <p-button label="Reset Password" icon="pi pi-refresh" [loading]="isResettingPassword" [disabled]="!resetPassword" (onClick)="onResetPassword()" severity="warn" styleClass="w-full" size="small"></p-button>
          </div>
          <div *ngIf="passwordChanged" style="display: flex; align-items: center; gap: 0.5rem; color: #16a34a; font-size: 0.85rem; font-weight: 600;">
            <i class="pi pi-check-circle"></i> Password reset successfully
          </div>
        </div>

        <!-- Action Buttons -->
        <div class="action-bar">
          <p-button label="Cancel" severity="secondary" variant="outlined" (onClick)="ref.close()"></p-button>
          <p-button label="Save Changes" icon="pi pi-check" [loading]="isSaving" (onClick)="save()" severity="success"></p-button>
        </div>

      </div>
    </div>
  `
})
export class EditUserComponent {
    config = inject(DynamicDialogConfig);
    ref = inject(DynamicDialogRef);
    http = inject(HttpClient);
    messageService = inject(MessageService);
    userStore = inject(UserRoleStore);

    user: IUser = this.config.data.user;
    roles: any[] = this.config.data.roles || [];
    isSelf = false;

    editData = {
        name: this.user.name,
        dob: this.user.dob ? new Date(this.user.dob) : (null as Date | null),
        joiningDate: this.user.joiningDate ? new Date(this.user.joiningDate) : (null as Date | null),
        alternativePhone: this.user.alternativePhone || '',
        address: this.user.address || '',
        isActive: this.user.isActive !== false
    };

    isSaving = false;
    resetPassword = '';
    isResettingPassword = false;
    passwordChanged = false;
    apiUrl = `${environment.apiBaseUrl}/user/admin/update-user/${this.user.id}`;

    get fullImgUrl() {
        if (!this.user.imgUrl) return '';
        if (this.user.imgUrl.startsWith('http')) return this.user.imgUrl;
        return `${environment.apiBaseUrl.replace('/api', '')}/uploads/${this.user.imgUrl}`;
    }

    ngOnInit() {
        // Check if editing self
        const currentUser = this.userStore.user();
        if (currentUser && currentUser.id === this.user.id) {
            this.isSelf = true;
        }
    }

    save() {
        this.isSaving = true;
        const payload = {
            name: this.editData.name,
            dob: this.editData.dob ? this.editData.dob.getTime() : null,
            joining_date: this.editData.joiningDate ? this.editData.joiningDate.getTime() : null,
            alternative_phone: this.editData.alternativePhone,
            address: this.editData.address,
            is_active: this.editData.isActive
        };

        this.http.patch<any>(this.apiUrl, payload).subscribe({
            next: (res) => {
                this.isSaving = false;
                if (res.success) {
                    this.ref.close(res.data); // return updated user
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message });
                }
            },
            error: (err) => {
                this.isSaving = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Failed to update' });
            }
        });
    }

    onResetPassword() {
        this.isResettingPassword = true;
        this.http
            .post<any>(`${environment.apiBaseUrl}/auth/changePasswordByAdmin`, {
                userId: this.user.id,
                newPassword: this.resetPassword
            })
            .subscribe({
                next: (res) => {
                    this.isResettingPassword = false;
                    if (res.success) {
                        this.passwordChanged = true;
                        this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Password reset successfully' });
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Password reset failed' });
                    }
                },
                error: (err) => {
                    this.isResettingPassword = false;
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Password reset failed' });
                }
            });
    }
}
