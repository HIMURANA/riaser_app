import { CommonModule } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Resignation } from '@/resignation/models/resignation.model';
import { ResignationService } from '@/resignation/services/resignation.service';
import { UsersStore } from '@/store/user/users.store';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { RippleModule } from 'primeng/ripple';
import { CommonService } from '@/shared/services/common.service';

export type DialogMode = 'approve' | 'reject';

@Component({
    selector: 'app-resignation-action-dialog',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, TextareaModule, RippleModule],
    templateUrl: './resignation-action-dialog.html',
    styleUrl: './resignation-action-dialog.scss'
})
export class ResignationActionDialog implements OnInit {
    private resignationService = inject(ResignationService);
    public usersStore = inject(UsersStore);
    public ref = inject(DynamicDialogRef);
    public config = inject(DynamicDialogConfig);
    private commonService = inject(CommonService);

    resignation!: Resignation;
    mode!: DialogMode;
    note = signal<string>('');
    isSubmitting = signal<boolean>(false);

    get isApprove() {
        return this.mode === 'approve';
    }

    get userName(): string {
        const u = this.usersStore.users().find((u) => u.user.id === this.resignation.user_id);
        return u?.user?.name ?? this.resignation.user?.name ?? 'Employee';
    }

    get avatarUrl(): string {
        const u = this.usersStore.users().find((x) => x.user.id === this.resignation.user_id)?.user;
        return this.commonService.getAvatarUrl(u?.imgUrl, u?.name ?? this.resignation.user?.name, {
            size: 80,
            background: 'random',
            defaultSrc: 'assets/layout/images/avatar.png'
        });
    }

    get lastWorkingDateLabel(): string {
        return new Date(this.resignation.last_working_date).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' });
    }

    ngOnInit() {
        this.resignation = this.config.data.resignation;
        this.mode = this.config.data.mode;
    }

    submit() {
        this.isSubmitting.set(true);
        const action$ = this.isApprove ? this.resignationService.approve(this.resignation.id, this.note()) : this.resignationService.reject(this.resignation.id, this.note());

        action$.subscribe({
            next: (res) => {
                this.isSubmitting.set(false);
                this.ref.close({ success: res.success, mode: this.mode, message: res.message });
            },
            error: (err) => {
                this.isSubmitting.set(false);
                this.ref.close({ success: false, mode: this.mode, message: err.error?.message || 'An error occurred' });
            }
        });
    }

    cancel() {
        this.ref.close(null);
    }
}
