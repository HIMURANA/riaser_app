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
import { SelectButton } from 'primeng/selectbutton';
import { TextareaModule } from 'primeng/textarea';
import { ToolbarModule } from 'primeng/toolbar';
import { TooltipModule } from 'primeng/tooltip';

import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import {
  MediaEditKind,
  MediaEditTask,
  MediaEditTaskStatus,
  MediaRequestListItem,
  MediaRequestStatus,
  propertyLabel
} from '@/media/models/media.model';
import { apiErrorMessage, MediaService } from '@/media/services/media.service';
import { MediaRequestTable } from '../media-request-table/media-request-table';
import { openMediaDetail } from '../media-dialogs';

type View = 'todo' | 'done';
type Action = 'estimate' | 'done' | 'sendBack';

/**
 * Creative Designer (photo) / Visual Designer (video) panel: give a start–finish estimate, then mark the edit done
 * (completion time is taken automatically). The kind comes from the route data.
 */
@Component({
  selector: 'app-media-editing-board',
  imports: [
    CommonModule, FormsModule, ButtonModule, DatePickerModule, DialogModule, DynamicDialogModule, InputTextModule,
    MessageModule, SelectButton, TextareaModule, ToolbarModule, TooltipModule, MediaRequestTable
  ],
  providers: [DialogService],
  templateUrl: './editing-board.html'
})
export class EditingBoard implements OnInit {
  /** Phones get the date picker as a centred pop-up instead of a small drop-down. */
  isMobile = typeof window !== 'undefined' && window.matchMedia('(max-width: 640px)').matches;

  private mediaService = inject(MediaService);
  private messageService = inject(MessageService);
  private dialogService = inject(DialogService);
  private route = inject(ActivatedRoute);
  menuStore = inject(MenuStore);
  userRoleStore = inject(UserRoleStore);

  kind: MediaEditKind = this.route.snapshot.data['kind'] ?? MediaEditKind.Photo;
  isVideo = this.kind === MediaEditKind.Video;
  kindLabel = this.isVideo ? 'Video' : 'Photo';
  taskStatus = MediaEditTaskStatus;
  propertyLabel = propertyLabel;

  canAct = computed(() => this.menuStore.hasPermission(
    this.isVideo ? ContentKeyEnum.MediaEditVideo : ContentKeyEnum.MediaEditPhoto, PermissionEnum.Write));

  viewOptions = [
    { label: 'To do', value: 'todo' as View },
    { label: 'Done', value: 'done' as View }
  ];
  view = signal<View>('todo');

  private requests = httpResource<ApiResponse<MediaRequestListItem[]>>(() =>
    this.mediaService.listUrl({
      statuses: this.view() === 'todo'
        ? [MediaRequestStatus.PiCodeAssigned, MediaRequestStatus.EditingScheduled]
        : [MediaRequestStatus.PiCodeAssigned, MediaRequestStatus.EditingScheduled, MediaRequestStatus.EditingDone, MediaRequestStatus.MediaUploaded, MediaRequestStatus.Completed],
      includeClosed: this.view() === 'done'
    })
  );

  /** Only requests that have a task of this kind, in the chosen view. */
  rows = computed(() => (this.requests.value()?.data ?? []).filter(r => {
    const t = this.taskOf(r);
    if (!t) return false;
    return this.view() === 'todo' ? t.status !== MediaEditTaskStatus.Done : t.status === MediaEditTaskStatus.Done;
  }));

  loading = computed(() => this.requests.isLoading());
  error = computed(() => this.requests.error());

  // Dialog state
  action: Action | null = null;
  target: MediaRequestListItem | null = null;
  task: MediaEditTask | null = null;
  estStart: Date | null = null;
  finish: Date | null = null;
  link = '';
  text = '';
  submitted = false;
  busy = false;

  constructor() {
    this.menuStore.load();
    this.userRoleStore.load();
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.queryParamMap.get('id'));
    if (id) openMediaDetail(this.dialogService, id);
  }

  reload() {
    this.requests.reload();
  }

  taskOf(r: MediaRequestListItem): MediaEditTask | undefined {
    return r.editTasks.find(t => t.kind === this.kind);
  }

  /** Unclaimed tasks are open to any editor of this kind; claimed ones only to their editor. */
  isMineOrFree(t: MediaEditTask | undefined): boolean {
    return !!t && (!t.assignee || t.assignee.id === this.userRoleStore.user()?.id);
  }

  openDetail(r: MediaRequestListItem) {
    openMediaDetail(this.dialogService, r.id);
  }

  open(action: Action, r: MediaRequestListItem) {
    const t = this.taskOf(r);
    if (!t) return;
    this.action = action;
    this.target = r;
    this.task = t;
    this.submitted = false;
    this.text = '';
    this.link = t.outputLink ?? '';
    this.estStart = t.estStartAt ? new Date(t.estStartAt) : new Date();
    this.finish = t.estCompleteAt ? new Date(t.estCompleteAt) : null;
  }

  closeDialog() {
    this.action = null;
    this.target = null;
    this.task = null;
  }

  get title(): string {
    return this.action === 'estimate' ? `${this.kindLabel} editing estimate`
      : this.action === 'done' ? `Mark ${this.kindLabel.toLowerCase()} editing done`
        : 'Send back for re-shoot';
  }

  get invalid(): boolean {
    if (this.action === 'estimate') return !this.estStart || !this.finish || this.finish <= this.estStart;
    if (this.action === 'done') return false; // the edited photos / video link is optional
    return !this.text.trim();
  }

  submit() {
    this.submitted = true;
    if (!this.target || !this.task || this.invalid) return;

    const call =
      this.action === 'estimate' ? this.mediaService.estimate(this.task.id, this.estStart!.getTime(), this.finish!.getTime())
        : this.action === 'done' ? this.mediaService.editDone(this.task.id, this.link.trim() || null, this.text.trim() || null)
          : this.mediaService.sendBack(this.target.id, this.text.trim());

    this.busy = true;
    call.subscribe({
      next: () => {
        this.busy = false;
        this.messageService.add({
          severity: this.action === 'sendBack' ? 'warn' : 'success',
          summary: 'Saved',
          detail: this.action === 'estimate' ? 'Estimate saved — SEO and the requester can plan around it.'
            : this.action === 'done' ? 'Editing marked done.'
              : 'Sent back to the shooter.'
        });
        this.closeDialog();
        this.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }
}
