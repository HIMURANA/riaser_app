import { CommonModule } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LeaveRecord } from '@/leave/models/leave.model';
import { LeaveService } from '@/leave/services/leave.service';
import { UsersStore } from '@/store/user/users.store';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { RippleModule } from 'primeng/ripple';
import { CommonService } from '@/shared/services/common.service';
import { environment } from '@/environments/environment';

export type DialogMode = 'approve' | 'reject';

@Component({
    selector: 'app-leave-action-dialog',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, TextareaModule, RippleModule],
    templateUrl: './leave-action-dialog.html',
    styleUrl: './leave-action-dialog.scss'
})
export class LeaveActionDialog implements OnInit {
    private leaveService = inject(LeaveService);
    public usersStore = inject(UsersStore);
    public ref = inject(DynamicDialogRef);
    public config = inject(DynamicDialogConfig);
    private commonService = inject(CommonService);

    leave!: LeaveRecord;
    mode!: DialogMode;
    note = signal<string>('');
    isSubmitting = signal<boolean>(false);
    mediaUrl = environment.mediaUrl;

    get attachmentUrl(): string | null {
        return this.leave.attachment_url ? `${this.mediaUrl}/${this.leave.attachment_url}` : null;
    }

    get isApprove() {
        return this.mode === 'approve';
    }

    get userName(): string {
        const u = this.usersStore.users().find((u) => u.user.id === (this.leave.user_id ?? this.leave.userId));
        return u?.user?.name ?? this.leave.user?.name ?? 'Employee';
    }

    get avatarUrl(): string {
        const u = this.usersStore.users().find((x) => x.user.id === (this.leave.user_id ?? this.leave.userId))?.user;
        return this.commonService.getAvatarUrl(u?.imgUrl, u?.name ?? this.leave.user?.name, {
            size: 80,
            background: 'random',
            defaultSrc: 'assets/layout/images/avatar.png'
        });
    }

    get dateRange(): string {
        const fmt = (ms: number | null | undefined) => (ms ? new Date(ms).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' }) : 'N/A');
        const start = fmt(this.leave.start_date ?? this.leave.roaster_date);
        const end = this.leave.end_date && this.leave.end_date !== this.leave.start_date ? fmt(this.leave.end_date) : null;
        return end ? `${start} → ${end}` : start;
    }

    ngOnInit() {
        this.leave = this.config.data.leave;
        this.mode = this.config.data.mode;
    }

    submit() {
        this.isSubmitting.set(true);
        const action$ = this.isApprove ? this.leaveService.approveLeave(this.leave.id, this.note()) : this.leaveService.rejectLeave(this.leave.id, this.note());

        action$.subscribe({
            next: (res) => {
                this.isSubmitting.set(false);
                this.ref.close({ success: res.success, mode: this.mode, message: res.message });
            },
            error: () => {
                this.isSubmitting.set(false);
                this.ref.close({ success: false, mode: this.mode, message: 'An error occurred' });
            }
        });
    }

    cancel() {
        this.ref.close(null);
    }
}
