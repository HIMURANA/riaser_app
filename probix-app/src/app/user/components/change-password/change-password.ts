import { MenuStore } from '@/store/user/menu.store';
import { AccessKeyEnum } from '@/core/models/permission.model';
import { Component, inject, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { PasswordModule } from 'primeng/password';
import { InputTextModule } from 'primeng/inputtext';
import { StepperModule } from 'primeng/stepper';
import { ToastModule } from 'primeng/toast';
import { SelectModule } from 'primeng/select';
import { InputOtpModule } from 'primeng/inputotp';
import { MessageModule } from 'primeng/message';
import { MessageService } from 'primeng/api';
import { AuthService } from '@/auth/services/auth.service';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';

@Component({
    selector: 'app-change-password',
    standalone: true,
    imports: [CommonModule, FormsModule, CardModule, ButtonModule, PasswordModule, InputTextModule, StepperModule, ToastModule, SelectModule, InputOtpModule, MessageModule],
    providers: [MessageService],
    templateUrl: './change-password.html'
})
export class ChangePasswordComponent implements OnInit, OnDestroy {
    private readonly menuStore = inject(MenuStore);
    authService = inject(AuthService);
    messageService = inject(MessageService);
    userRoleStore = inject(UserRoleStore);
    usersStore = inject(UsersStore);

    // Employee self-service state
    currentStep = 0;
    otpValue: any = '';
    newPassword = '';
    confirmPassword = '';
    verifyToken = '';
    isSendingOtp = false;
    isVerifying = false;
    isChangingPassword = false;
    otpSent = false;
    otpVerified = false;
    countdown = 0;
    countdownInterval: any = null;

    // HR admin state
    selectedUserId: number | null = null;
    adminNewPassword = '';
    isAdminChanging = false;
    userOptions: any[] = [];

    get userPhone(): string {
        return this.userRoleStore.user()?.phone || '';
    }

    get maskedPhone(): string {
        const phone = this.userPhone;
        if (!phone || phone.length < 4) return phone;
        return phone.slice(0, -4).replace(/./g, '*') + phone.slice(-4);
    }

    get isAdmin(): boolean {
        const user = this.userRoleStore.user();
        if (user?.isSuper) return true;
        const roles = this.userRoleStore.roles();
        return this.menuStore.hasPermission(AccessKeyEnum.PasswordResetOthers, 'write');
    }

    get passwordsMatch(): boolean {
        return this.newPassword === this.confirmPassword && this.newPassword.length > 0;
    }

    ngOnInit() {
        if (this.isAdmin) {
            this.usersStore.load();
        }
    }

    ngOnDestroy() {
        this.clearCountdown();
    }

    // ---- Employee Self-Service Methods ----

    sendOtp() {
        this.isSendingOtp = true;
        this.authService.sendOtp(this.userPhone).subscribe({
            next: (res: any) => {
                this.isSendingOtp = false;
                if (res.success) {
                    this.otpSent = true;
                    this.currentStep = 1;
                    this.startCountdown();
                    this.messageService.add({ severity: 'success', summary: 'OTP Sent', detail: 'OTP has been sent to your phone' });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message || 'Failed to send OTP' });
                }
            },
            error: (err: any) => {
                this.isSendingOtp = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Failed to send OTP' });
            }
        });
    }

    verifyOtp() {
        if (!this.otpValue || String(this.otpValue).length < 5) {
            this.messageService.add({ severity: 'warn', summary: 'Warning', detail: 'Please enter the complete OTP code' });
            return;
        }
        this.isVerifying = true;
        this.authService.verifyOtp(this.userPhone, Number(this.otpValue)).subscribe({
            next: (res: any) => {
                this.isVerifying = false;
                if (res.success) {
                    this.otpVerified = true;
                    this.verifyToken = res.token || res.Token;
                    this.currentStep = 2;
                    this.clearCountdown();
                    this.messageService.add({ severity: 'success', summary: 'Verified', detail: 'OTP verified successfully' });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message || 'Invalid OTP' });
                }
            },
            error: (err: any) => {
                this.isVerifying = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Verification failed' });
            }
        });
    }

    changeOwnPassword() {
        if (!this.passwordsMatch) {
            this.messageService.add({ severity: 'warn', summary: 'Warning', detail: 'Passwords do not match' });
            return;
        }
        this.isChangingPassword = true;
        this.authService.resetPassword(this.userPhone, this.newPassword, this.verifyToken).subscribe({
            next: (res: any) => {
                this.isChangingPassword = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Password changed successfully!' });
                    this.resetSelfServiceForm();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message || 'Password change failed' });
                }
            },
            error: (err: any) => {
                this.isChangingPassword = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Password change failed' });
            }
        });
    }

    // ---- HR Admin Methods ----

    changePasswordByAdmin() {
        if (!this.selectedUserId || !this.adminNewPassword) {
            this.messageService.add({ severity: 'warn', summary: 'Warning', detail: 'Please select a user and enter a new password' });
            return;
        }
        this.isAdminChanging = true;
        this.authService.changePasswordByAdmin(this.selectedUserId, this.adminNewPassword).subscribe({
            next: (res: any) => {
                this.isAdminChanging = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Employee password changed successfully!' });
                    this.selectedUserId = null;
                    this.adminNewPassword = '';
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message || 'Password change failed' });
                }
            },
            error: (err: any) => {
                this.isAdminChanging = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Password change failed' });
            }
        });
    }

    // ---- Helpers ----

    startCountdown() {
        this.countdown = 120;
        this.clearCountdown();
        this.countdownInterval = setInterval(() => {
            this.countdown--;
            if (this.countdown <= 0) {
                this.clearCountdown();
            }
        }, 1000);
    }

    clearCountdown() {
        if (this.countdownInterval) {
            clearInterval(this.countdownInterval);
            this.countdownInterval = null;
        }
    }

    get formattedCountdown(): string {
        const mins = Math.floor(this.countdown / 60);
        const secs = this.countdown % 60;
        return `${mins}:${secs.toString().padStart(2, '0')}`;
    }

    resetSelfServiceForm() {
        this.currentStep = 0;
        this.otpValue = '';
        this.newPassword = '';
        this.confirmPassword = '';
        this.verifyToken = '';
        this.otpSent = false;
        this.otpVerified = false;
        this.clearCountdown();
    }
}
