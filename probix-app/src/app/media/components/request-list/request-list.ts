import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { SelectButton } from 'primeng/selectbutton';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ToolbarModule } from 'primeng/toolbar';
import { TooltipModule } from 'primeng/tooltip';

import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MediaRequestListItem, MediaRequestStatus, OPEN_STATUSES } from '@/media/models/media.model';
import { apiErrorMessage, MediaService } from '@/media/services/media.service';
import { MediaRequestTable } from '../media-request-table/media-request-table';
import { openMediaDetail, openMediaRequestForm } from '../media-dialogs';

type View = 'open' | 'completed' | 'closed';

/** Product person's panel: request shoots, follow their progress, edit/cancel while waiting for approval. */
@Component({
  selector: 'app-media-request-list',
  imports: [
    CommonModule, FormsModule, ButtonModule, DialogModule, DynamicDialogModule, IconFieldModule, InputIconModule,
    InputTextModule, MessageModule, SelectButton, TextareaModule, ToggleSwitchModule, ToolbarModule, TooltipModule,
    MediaRequestTable
  ],
  providers: [DialogService],
  templateUrl: './request-list.html'
})
export class RequestList implements OnInit, OnDestroy {
  private mediaService = inject(MediaService);
  private messageService = inject(MessageService);
  private dialogService = inject(DialogService);
  private route = inject(ActivatedRoute);
  menuStore = inject(MenuStore);
  userRoleStore = inject(UserRoleStore);

  canRequest = computed(() => this.menuStore.hasPermission(ContentKeyEnum.MediaRequest, PermissionEnum.Write));

  viewOptions = [
    { label: 'In progress', value: 'open' as View },
    { label: 'Onboarded', value: 'completed' as View },
    { label: 'Rejected / Cancelled', value: 'closed' as View }
  ];
  view = signal<View>('open');
  mine = signal(false);
  search = signal('');
  private searchTimer?: ReturnType<typeof setTimeout>;

  requests = httpResource<ApiResponse<MediaRequestListItem[]>>(() =>
    this.mediaService.listUrl({
      statuses: this.view() === 'open' ? OPEN_STATUSES
        : this.view() === 'completed' ? [MediaRequestStatus.Completed]
          : [MediaRequestStatus.Rejected, MediaRequestStatus.Cancelled],
      mine: this.mine(),
      search: this.search()
    })
  );

  // Cancel dialog
  cancelTarget: MediaRequestListItem | null = null;
  cancelReason = '';
  busy = false;

  constructor() {
    this.menuStore.load();
    this.userRoleStore.load();
  }

  ngOnInit(): void {
    // Notification links point here with ?id=…
    const id = Number(this.route.snapshot.queryParamMap.get('id'));
    if (id) this.openDetail(id);
  }

  onSearch(value: string) {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.search.set(value), 350);
  }

  isOwnWaiting(r: MediaRequestListItem): boolean {
    return r.status === MediaRequestStatus.Requested && r.requestedBy?.id === this.userRoleStore.user()?.id;
  }

  newRequest() {
    openMediaRequestForm(this.dialogService)?.onClose.subscribe(res => res && this.requests.reload());
  }

  openEdit(r: MediaRequestListItem) {
    openMediaRequestForm(this.dialogService, r.id)?.onClose.subscribe(res => res && this.requests.reload());
  }

  openDetail(id: number) {
    openMediaDetail(this.dialogService, id);
  }

  askCancel(r: MediaRequestListItem) {
    this.cancelTarget = r;
    this.cancelReason = '';
  }

  confirmCancel() {
    if (!this.cancelTarget) return;
    this.busy = true;
    this.mediaService.cancel(this.cancelTarget.id, this.cancelReason || undefined).subscribe({
      next: () => {
        this.busy = false;
        this.cancelTarget = null;
        this.messageService.add({ severity: 'warn', summary: 'Cancelled', detail: 'Shoot request cancelled.' });
        this.requests.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }

  ngOnDestroy(): void {
    clearTimeout(this.searchTimer);
  }
}
