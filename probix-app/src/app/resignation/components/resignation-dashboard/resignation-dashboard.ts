import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Resignation } from '@/resignation/models/resignation.model';
import { ResignationService } from '@/resignation/services/resignation.service';
import { UsersStore } from '@/store/user/users.store';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectButtonModule } from 'primeng/selectbutton';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { MessageService } from 'primeng/api';
import { DialogService, DynamicDialogRef } from 'primeng/dynamicdialog';
import { CommonService } from '@/shared/services/common.service';
import { ResignationActionDialog } from '../resignation-action-dialog/resignation-action-dialog';

@Component({
    selector: 'app-resignation-dashboard',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, InputTextModule, SelectButtonModule, ToastModule, TooltipModule],
    providers: [DialogService, MessageService],
    templateUrl: './resignation-dashboard.html',
    styleUrl: './resignation-dashboard.scss'
})
export class ResignationDashboard implements OnInit {
    private resignationService = inject(ResignationService);
    public usersStore = inject(UsersStore);
    private dialogService = inject(DialogService);
    private messageService = inject(MessageService);
    private commonService = inject(CommonService);
    private dialogRef: DynamicDialogRef | undefined;

    all = signal<Resignation[]>([]);
    isLoading = signal<boolean>(false);

    searchQuery = signal<string>('');
    statusFilter = signal<string>('Pending');

    statusOptions = [
        { label: 'Active', value: 'Pending' },
        { label: 'Approved', value: 'Approved' },
        { label: 'Rejected', value: 'Rejected' },
        { label: 'All', value: 'All' }
    ];

    filtered = computed(() => {
        const q = this.searchQuery().toLowerCase();
        const status = this.statusFilter();
        const allUsers = this.usersStore.users();

        return this.all()
            .filter((r) => {
                if (status !== 'All' && r.status !== status) return false;

                const u = allUsers.find((user) => user.user.id === r.user_id);
                const name = (u?.user.name || r.user?.name || '').toLowerCase();
                const empId = (u?.user.employeeId || r.user?.employeeId || '').toLowerCase();
                if (q && !name.includes(q) && !empId.includes(q)) return false;

                return true;
            })
            .sort((a, b) => (b.createdAt || 0) - (a.createdAt || 0));
    });

    ngOnInit() {
        this.usersStore.load();
        this.fetch();
    }

    fetch() {
        this.isLoading.set(true);
        this.resignationService.getAll().subscribe({
            next: (res) => {
                if (res.success) this.all.set(res.data);
                this.isLoading.set(false);
            },
            error: () => this.isLoading.set(false)
        });
    }

    getUser(userId: number) {
        return this.usersStore.users().find((u) => u.user.id === userId)?.user;
    }

    getAvatar(userId: number, fallbackName?: string): string {
        const user = this.getUser(userId);
        return this.commonService.getAvatarUrl(user?.imgUrl, user?.name || fallbackName, { size: 80, background: 'random' });
    }

    msToDateStr(ms: number | null | undefined): string {
        if (!ms) return 'N/A';
        return new Date(ms).toLocaleDateString();
    }

    openActionDialog(resignation: Resignation, mode: 'approve' | 'reject') {
        this.dialogRef = this.dialogService.open(ResignationActionDialog, {
            showHeader: false,
            modal: true,
            dismissableMask: true,
            contentStyle: { padding: '0', borderRadius: '1.5rem', overflow: 'hidden' },
            style: { borderRadius: '1.5rem' },
            data: { resignation, mode }
        });

        this.dialogRef.onClose.subscribe((result) => {
            if (!result) return;

            if (result.success) {
                const isApprove = result.mode === 'approve';
                this.messageService.add({
                    severity: isApprove ? 'success' : 'info',
                    summary: isApprove ? 'Resignation Approved' : 'Resignation Rejected',
                    detail: isApprove ? "The employee's last working day has been recorded." : 'The resignation request has been rejected.',
                    life: 4000
                });
                this.fetch();
            } else {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Action Failed',
                    detail: result.message || 'Could not complete the action. Please try again.',
                    life: 4000
                });
            }
        });
    }
}
