import { MenuStore } from '@/store/user/menu.store';
import { AccessKeyEnum } from '@/core/models/permission.model';
import { Component, ElementRef, inject, OnInit, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { DatePickerModule } from 'primeng/datepicker';
import { AvatarModule } from 'primeng/avatar';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { DialogModule } from 'primeng/dialog';
import { TabsModule } from 'primeng/tabs';
import { TooltipModule } from 'primeng/tooltip';
import { ChangePasswordComponent } from '../change-password/change-password';
import { environment } from '@/environments/environment';
import { UserRoleStore } from '@/store/user/user-role.store';
import { AuthService } from '@/auth/services/auth.service';
import { IUser } from '@/auth/auth.model';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { PersonalInfoForm } from '../personal-info-form/personal-info-form';
import { EducationList } from '../education-list/education-list';
import { JobExperienceList } from '../job-experience-list/job-experience-list';
import { PersonalInfoService } from '../../services/personal-info.service';
import { MyPayslipList } from '@/payroll/components/my-payslip-list/my-payslip-list';
import { ResignationApply } from '@/resignation/components/resignation-apply/resignation-apply';

@Component({
    selector: 'app-profile',
    standalone: true,
    imports: [
        CommonModule,
        FormsModule,
        CardModule,
        ButtonModule,
        InputTextModule,
        DatePickerModule,
        AvatarModule,
        ToastModule,
        IconFieldModule,
        InputIconModule,
        DialogModule,
        TabsModule,
        TooltipModule,
        ChangePasswordComponent,
        PersonalInfoForm,
        EducationList,
        JobExperienceList,
        MyPayslipList,
        ResignationApply
    ],
    providers: [MessageService],
    templateUrl: './profile.html',
    styles: [
        `
            .avatar-wrapper {
                position: relative;
                display: inline-block;
                border-radius: 50%;
                overflow: hidden;
                cursor: pointer;
            }
            .avatar-overlay {
                position: absolute;
                top: 0;
                left: 0;
                right: 0;
                bottom: 0;
                background: rgba(0, 0, 0, 0.5);
                display: flex;
                align-items: center;
                justify-content: center;
                opacity: 0;
                transition: opacity 0.3s;
            }
            .avatar-wrapper:hover .avatar-overlay {
                opacity: 1;
            }
        `
    ]
})
export class ProfileComponent implements OnInit {
    private readonly menuStore = inject(MenuStore);
    userRoleStore = inject(UserRoleStore);
    http = inject(HttpClient);
    messageService = inject(MessageService);
    authService = inject(AuthService);
    route = inject(ActivatedRoute);
    private router = inject(Router);
    personalInfoService = inject(PersonalInfoService);

    @ViewChild('fileInput') fileInput!: ElementRef;

    apiUrl = (path: string) => `${environment.apiBaseUrl}/user/${path}`;

    /** userId of the profile being viewed (self or, for HR, another employee). */
    targetUserId = 0;
    isOwnProfile = true;
    userRoles: any[] = [];

    profileData: any = {
        name: '',
        dob: null as Date | null,
        joiningDate: null as Date | null,
        alternativePhone: '',
        address: '',
        imgUrl: '',
        email: '',
        phone: '',
        isProfileVerified: false,
        employeeId: '',
        isActive: true
    };

    isLoading = false;
    isUploading = false;
    isVerifyingProfile = false;
    isDownloadingCv = false;
    showPasswordDialog = false;

    get isAdminOrHR(): boolean {
        const user = this.userRoleStore.user();
        if (user?.isSuper) return true;
        const roles = this.userRoleStore.roles();
        return this.menuStore.hasPermission(AccessKeyEnum.HrEmployeeRecords);
    }

    /** Can the current viewer edit the profile being shown. */
    get canEdit(): boolean {
        return this.isOwnProfile || this.isAdminOrHR;
    }

    /** HR/admin viewing someone else's not-yet-verified profile can verify it. */
    get canVerifyProfile(): boolean {
        return this.isAdminOrHR && !this.isOwnProfile && !this.profileData.isProfileVerified;
    }

    /** "3 years 2 months" since the joining date, for the At a glance panel. */
    get tenureText(): string {
        const d: Date | null = this.profileData.joiningDate;
        if (!d) return '';
        const now = new Date();
        let months = (now.getFullYear() - d.getFullYear()) * 12 + (now.getMonth() - d.getMonth());
        if (now.getDate() < d.getDate()) months--;
        if (months < 0) return 'Starts in the future';
        if (months < 1) return 'Less than a month';
        const years = Math.floor(months / 12);
        const rest = months % 12;
        const parts = [years ? `${years} year${years === 1 ? '' : 's'}` : '', rest ? `${rest} month${rest === 1 ? '' : 's'}` : ''].filter(Boolean);
        return parts.join(' ');
    }

    get ageText(): string {
        const d: Date | null = this.profileData.dob;
        if (!d) return '';
        const now = new Date();
        let age = now.getFullYear() - d.getFullYear();
        if (now.getMonth() < d.getMonth() || (now.getMonth() === d.getMonth() && now.getDate() < d.getDate())) age--;
        return age >= 0 ? `${age} years old` : '';
    }

    backToList() {
        this.router.navigate(['/profile/list']);
    }

    get fullImgUrl() {
        if (this.profileData.imgUrl) {
            if (this.profileData.imgUrl.startsWith('http')) return this.profileData.imgUrl;
            return `${environment.apiBaseUrl.replace('/api', '')}/uploads/${this.profileData.imgUrl}`;
        }
        return 'https://app.hazira.com/content/images/person.svg';
    }

    ngOnInit() {
        const routeUserId = this.route.snapshot.paramMap.get('userId');
        const currentUserId = this.authService.getCurrentUserId();

        if (routeUserId && Number(routeUserId) !== currentUserId) {
            this.targetUserId = Number(routeUserId);
            this.isOwnProfile = false;
            this.loadOtherProfile();
        } else {
            this.targetUserId = currentUserId;
            this.isOwnProfile = true;
            this.loadOwnProfile();
        }
    }

    loadOwnProfile() {
        const user = this.userRoleStore.user();
        if (user) {
            this.applyProfileData(user);
            this.userRoles = this.userRoleStore.roles();
        } else {
            this.http.get<any>(this.apiUrl('me')).subscribe((res) => {
                if (res.success && res.data) {
                    this.applyProfileData(res.data.user);
                    this.userRoles = res.data.roles || [];
                }
            });
        }
    }

    loadOtherProfile() {
        this.isLoading = true;
        this.http.get<any>(this.apiUrl(`admin/${this.targetUserId}`)).subscribe({
            next: (res) => {
                this.isLoading = false;
                if (res.success && res.data) {
                    this.applyProfileData(res.data.user);
                    this.userRoles = res.data.roles || [];
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Unable to load this employee profile' });
                }
            },
            error: (err) => {
                this.isLoading = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'You do not have permission to view this employee profile' });
            }
        });
    }

    private applyProfileData(u: any) {
        this.profileData.name = u.name;
        this.profileData.alternativePhone = u.alternativePhone || '';
        this.profileData.address = u.address || '';
        this.profileData.imgUrl = u.imgUrl || '';
        this.profileData.email = u.email || '';
        this.profileData.phone = u.phone || '';
        this.profileData.dob = u.dob ? new Date(u.dob) : null;
        this.profileData.joiningDate = u.joiningDate ? new Date(u.joiningDate) : null;
        this.profileData.isProfileVerified = !!u.isProfileVerified;
        this.profileData.employeeId = u.employeeId || '';
        this.profileData.isActive = u.isActive !== false;
    }

    verifyProfile() {
        if (!this.canVerifyProfile) return;

        this.isVerifyingProfile = true;
        this.http.put<any>(this.apiUrl(`admin/${this.targetUserId}/verify-profile`), {}).subscribe({
            next: (res) => {
                this.isVerifyingProfile = false;
                if (res.success) {
                    this.profileData.isProfileVerified = true;
                    this.messageService.add({ severity: 'success', summary: 'Verified', detail: 'Employee profile marked as verified' });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Verification failed' });
                }
            },
            error: (err) => {
                this.isVerifyingProfile = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Verification failed' });
            }
        });
    }

    onAvatarClick() {
        if (!this.isOwnProfile) return;
        this.fileInput.nativeElement.click();
    }

    onFileSelected(event: any) {
        const file = event.target.files[0];
        if (file) {
            this.uploadAvatar(file);
        }
    }

    uploadAvatar(file: File) {
        this.isUploading = true;
        const formData = new FormData();
        formData.append('file', file);

        this.http.post<any>(this.apiUrl('upload-avatar'), formData).subscribe({
            next: (res) => {
                this.isUploading = false;
                if (res.success) {
                    this.profileData.imgUrl = res.data.imgUrl;
                    this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Avatar updated successfully' });
                    this.updateUserStore({ imgUrl: res.data.imgUrl });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message });
                }
            },
            error: (err) => {
                this.isUploading = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Failed to upload avatar' });
            }
        });
    }

    saveProfile() {
        this.isLoading = true;
        const payload = {
            name: this.profileData.name,
            dob: this.profileData.dob ? this.profileData.dob.getTime() : null,
            joining_date: this.profileData.joiningDate ? this.profileData.joiningDate.getTime() : null,
            alternative_phone: this.profileData.alternativePhone,
            address: this.profileData.address
        };

        const request$ = this.isOwnProfile ? this.http.patch<any>(this.apiUrl('update-profile'), payload) : this.http.patch<any>(this.apiUrl(`admin/update-user/${this.targetUserId}`), payload);

        request$.subscribe({
            next: (res) => {
                this.isLoading = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Profile updated successfully' });
                    if (this.isOwnProfile) {
                        this.userRoleStore.set(res.data);
                    }
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message });
                }
            },
            error: (err) => {
                this.isLoading = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Failed to update profile' });
            }
        });
    }

    downloadCv() {
        this.isDownloadingCv = true;
        this.personalInfoService.downloadCvPdf(this.targetUserId).subscribe({
            next: (blob) => {
                this.isDownloadingCv = false;
                const url = window.URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = url;
                a.download = `${(this.profileData.name || 'Employee').replace(/[^\w\- ]+/g, '')}_CV.pdf`;
                document.body.appendChild(a);
                a.click();
                a.remove();
                window.URL.revokeObjectURL(url);
            },
            error: (err) => {
                this.isDownloadingCv = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Failed to generate CV' });
            }
        });
    }

    updateUserStore(partialUser: Partial<IUser>) {
        const currentStore = this.userRoleStore.userRoles();
        if (currentStore) {
            const updatedStore = {
                ...currentStore,
                user: { ...currentStore.user, ...partialUser }
            };
            this.userRoleStore.set(updatedStore);
        }
    }
}
