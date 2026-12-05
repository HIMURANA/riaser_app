import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { Select } from 'primeng/select';
import { SelectButton } from 'primeng/selectbutton';
import { TextareaModule } from 'primeng/textarea';
import { ToolbarModule } from 'primeng/toolbar';
import { TooltipModule } from 'primeng/tooltip';

import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MediaRequestListItem, MediaRequestStatus, propertyLabel, UserRef } from '@/media/models/media.model';
import { apiErrorMessage, MediaService } from '@/media/services/media.service';
import { MediaRequestTable } from '../media-request-table/media-request-table';
import { openMediaDetail } from '../media-dialogs';

type Column = 'new' | 'scheduled' | 'done';
type Action = 'approve' | 'reschedule' | 'reject' | 'done' | 'cancel';

/** Shooter's panel (media_shoot_approval): approve or reschedule requests, then mark the shoot done. */
@Component({
  selector: 'app-media-shoot-board',
  imports: [
    CommonModule, FormsModule, ButtonModule, DatePickerModule, DialogModule, DynamicDialogModule, InputTextModule,
    MessageModule, Select, SelectButton, TextareaModule, ToolbarModule, TooltipModule, MediaRequestTable
  ],
  providers: [DialogService],
  templateUrl: './shoot-board.html'
})
export class ShootBoard implements OnInit {
  /** Phones get the date picker as a centred pop-up instead of a small drop-down. */
  isMobile = typeof window !== 'undefined' && window.matchMedia('(max-width: 640px)').matches;

  private mediaService = inject(MediaService);
  private messageService = inject(MessageService);
  private dialogService = inject(DialogService);
  private route = inject(ActivatedRoute);
  menuStore = inject(MenuStore);
  userRoleStore = inject(UserRoleStore);

  statusEnum = MediaRequestStatus;
  propertyLabel = propertyLabel;
  canAct = computed(() => this.menuStore.hasPermission(ContentKeyEnum.MediaShootApproval, PermissionEnum.Write));

  columnOptions = [
    { label: 'New requests', value: 'new' as Column },
    { label: 'Scheduled & re-shoots', value: 'scheduled' as Column },
    { label: 'Shot', value: 'done' as Column }
  ];
  column = signal<Column>('new');

  requests = httpResource<ApiResponse<MediaRequestListItem[]>>(() =>
    this.mediaService.listUrl({
      statuses: this.column() === 'new' ? [MediaRequestStatus.Requested]
        : this.column() === 'scheduled' ? [MediaRequestStatus.Scheduled, MediaRequestStatus.ReshootRequested]
          : [MediaRequestStatus.ShootDone, MediaRequestStatus.PiCodeAssigned, MediaRequestStatus.EditingScheduled,
            MediaRequestStatus.EditingDone, MediaRequestStatus.MediaUploaded],
    })
  );

  shooters = httpResource<ApiResponse<UserRef[]>>(() => this.mediaService.assigneesUrl(ContentKeyEnum.MediaShootApproval));

  // Action dialog state
  action: Action | null = null;
  target: MediaRequestListItem | null = null;
  date: Date | null = null;
  assigneeId: number | null = null;
  text = '';
  link = '';
  busy = false;
  submitted = false;
  now = new Date();

  constructor() {
    this.menuStore.load();
    this.userRoleStore.load();
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.queryParamMap.get('id'));
    if (id) openMediaDetail(this.dialogService, id);
  }

  openDetail(r: MediaRequestListItem) {
    openMediaDetail(this.dialogService, r.id);
  }

  open(action: Action, r: MediaRequestListItem) {
    this.action = action;
    this.target = r;
    this.submitted = false;
    this.text = '';
    this.link = '';
    this.now = new Date();
    this.assigneeId = r.assignee?.id ?? this.userRoleStore.user()?.id ?? null;
    this.date = action === 'done' ? new Date()
      : r.scheduledDate ? new Date(r.scheduledDate)
        : new Date(r.preferredDate);
  }

  closeDialog() {
    this.action = null;
    this.target = null;
  }

  get title(): string {
    switch (this.action) {
      case 'approve': return 'Approve & schedule shoot';
      case 'reschedule': return 'Reschedule shoot';
      case 'reject': return 'Reject request';
      case 'done': return 'Mark shoot done';
      case 'cancel': return 'Cancel shoot';
      default: return '';
    }
  }

  get needsDate(): boolean {
    return this.action === 'approve' || this.action === 'reschedule' || this.action === 'done';
  }

  get needsReason(): boolean {
    return this.action === 'reschedule' || this.action === 'reject';
  }

  submit() {
    this.submitted = true;
    const r = this.target;
    if (!r || !this.action) return;
    if (this.needsDate && !this.date) return;
    if (this.needsReason && !this.text.trim()) return;

    const at = this.date?.getTime() ?? 0;
    const note = this.text.trim() || null;
    const call =
      this.action === 'approve' ? this.mediaService.approve(r.id, at, this.assigneeId, note)
        : this.action === 'reschedule' ? this.mediaService.reschedule(r.id, at, this.text.trim())
          : this.action === 'reject' ? this.mediaService.reject(r.id, this.text.trim())
            : this.action === 'done' ? this.mediaService.shootDone(r.id, at, this.link.trim() || null, note)
              : this.mediaService.cancel(r.id, note ?? undefined);

    this.busy = true;
    call.subscribe({
      next: () => {
        this.busy = false;
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: `${this.title} — done.` });
        this.closeDialog();
        this.requests.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }
}
