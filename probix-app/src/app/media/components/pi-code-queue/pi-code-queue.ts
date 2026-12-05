import { Component, computed, inject, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';
import { ToolbarModule } from 'primeng/toolbar';
import { TooltipModule } from 'primeng/tooltip';

import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MediaRequestListItem, MediaRequestStatus, PiCodeCheck, propertyLabel, propertySize, propertyTypeLabel } from '@/media/models/media.model';
import { apiErrorMessage, MediaService } from '@/media/services/media.service';
import { MediaRequestTable } from '../media-request-table/media-request-table';
import { openMediaDetail } from '../media-dialogs';

/** QC's panel (media_pi_code): give each freshly shot property its PI code, or send the footage back for a re-shoot. */
@Component({
  selector: 'app-media-pi-code-queue',
  imports: [
    CommonModule, FormsModule, ButtonModule, DialogModule, DynamicDialogModule, InputTextModule, MessageModule,
    TextareaModule, ToolbarModule, TooltipModule, MediaRequestTable
  ],
  providers: [DialogService],
  templateUrl: './pi-code-queue.html'
})
export class PiCodeQueue implements OnInit, OnDestroy {
  private mediaService = inject(MediaService);
  private messageService = inject(MessageService);
  private dialogService = inject(DialogService);
  private route = inject(ActivatedRoute);
  menuStore = inject(MenuStore);

  propertyLabel = propertyLabel;
  propertySize = propertySize;
  propertyTypeLabel = propertyTypeLabel;
  canAct = computed(() => this.menuStore.hasPermission(ContentKeyEnum.MediaPiCode, PermissionEnum.Write));

  requests = httpResource<ApiResponse<MediaRequestListItem[]>>(() =>
    this.mediaService.listUrl({ statuses: [MediaRequestStatus.ShootDone] })
  );

  // PI code dialog
  target: MediaRequestListItem | null = null;
  piCode = '';
  check: PiCodeCheck | null = null;
  checking = false;
  private checkTimer?: ReturnType<typeof setTimeout>;

  // Send-back dialog
  sendBackTarget: MediaRequestListItem | null = null;
  reason = '';
  submitted = false;
  busy = false;

  constructor() {
    this.menuStore.load();
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.queryParamMap.get('id'));
    if (id) openMediaDetail(this.dialogService, id);
  }

  openDetail(r: MediaRequestListItem) {
    openMediaDetail(this.dialogService, r.id);
  }

  openAssign(r: MediaRequestListItem) {
    this.target = r;
    this.piCode = r.piCode ?? '';
    this.check = null;
    // Pre-fill with the next free "PI n" when the property has no code yet.
    this.runCheck(this.piCode, !r.piCode);
  }

  onCodeChange(value: string) {
    clearTimeout(this.checkTimer);
    this.checkTimer = setTimeout(() => this.runCheck(value, false), 300);
  }

  private runCheck(code: string, useSuggestion: boolean) {
    this.checking = true;
    this.mediaService.checkPiCode(code, this.target?.productId).subscribe({
      next: (res) => {
        this.checking = false;
        this.check = res.data;
        if (useSuggestion && !this.piCode) {
          this.piCode = res.data.suggestion;
          this.runCheck(this.piCode, false);
        }
      },
      error: () => (this.checking = false)
    });
  }

  useSuggestion() {
    if (!this.check) return;
    this.piCode = this.check.suggestion;
    this.runCheck(this.piCode, false);
  }

  get canSave(): boolean {
    return !!this.check?.valid && !!this.check?.available && !this.checking;
  }

  assign() {
    if (!this.target || !this.canSave) return;
    this.busy = true;
    this.mediaService.assignPiCode(this.target.id, this.piCode).subscribe({
      next: (res) => {
        this.busy = false;
        this.messageService.add({ severity: 'success', summary: 'PI code assigned', detail: `${res.data.piCode} — editors have been notified.` });
        this.target = null;
        this.requests.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }

  openSendBack(r: MediaRequestListItem) {
    this.sendBackTarget = r;
    this.reason = '';
    this.submitted = false;
  }

  sendBack() {
    this.submitted = true;
    if (!this.sendBackTarget || !this.reason.trim()) return;
    this.busy = true;
    this.mediaService.sendBack(this.sendBackTarget.id, this.reason.trim()).subscribe({
      next: () => {
        this.busy = false;
        this.messageService.add({ severity: 'warn', summary: 'Sent back', detail: 'The shooter has been asked to re-shoot.' });
        this.sendBackTarget = null;
        this.requests.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }

  ngOnDestroy(): void {
    clearTimeout(this.checkTimer);
  }
}
