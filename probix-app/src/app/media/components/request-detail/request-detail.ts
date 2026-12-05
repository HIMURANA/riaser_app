import { Component, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { DialogService, DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { HttpClient } from '@angular/common/http';
import { environment } from '@/environments/environment';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { PropertyMedia } from '@/product/components/property-media/property-media';
import { OnboardRequest } from '@/product/components/onboard-request/onboard-request';
import { OnboardApprove } from '@/product/components/onboard-approve/onboard-approve';
import { MessageModule } from 'primeng/message';
import { Skeleton } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TimelineModule } from 'primeng/timeline';

import { ApiResponse } from '@/store/master/master.interface';
import {
  MediaEditKind,
  MediaEditTaskStatusOptions,
  MediaPipelineSteps,
  MediaPriorityOptions,
  MediaRequestDetail,
  MediaRequestStatus,
  MediaShootTypeOptions,
  MediaStatusOptions,
  optionOf,
  propertyLabel,
  propertyTypeLabel
} from '@/media/models/media.model';
import { MediaService } from '@/media/services/media.service';

/** Read-only view of one shoot request: where it is in the pipeline, who did what, and when. config.data.id */
@Component({
  selector: 'app-media-request-detail',
  imports: [CommonModule, ButtonModule, MessageModule, Skeleton, TagModule, TimelineModule],
  providers: [DialogService],
  templateUrl: './request-detail.html'
})
export class RequestDetail {
  private mediaService = inject(MediaService);
  ref = inject(DynamicDialogRef);
  config = inject(DynamicDialogConfig);
  private dialogService = inject(DialogService);
  private http = inject(HttpClient);
  menuStore = inject(MenuStore);

  detail = httpResource<ApiResponse<MediaRequestDetail>>(() => this.mediaService.detailUrl(this.config.data.id));

  steps = MediaPipelineSteps;
  editKind = MediaEditKind;
  statusEnum = MediaRequestStatus;
  propertyLabel = propertyLabel;
  propertyTypeLabel = propertyTypeLabel;

  request = computed(() => this.detail.value()?.data);

  /** Index of the current step in the main pipeline; a re-shoot sits at "Scheduled". */
  currentStep = computed(() => {
    const r = this.request();
    if (!r) return -1;
    const status = r.status === MediaRequestStatus.ReshootRequested ? MediaRequestStatus.Scheduled : r.status;
    return this.steps.findIndex(s => s.value === status);
  });

  isClosedOff = computed(() => {
    const s = this.request()?.status;
    return s === MediaRequestStatus.Rejected || s === MediaRequestStatus.Cancelled;
  });

  status = (s: MediaRequestStatus | null | undefined) => optionOf(MediaStatusOptions, s ?? undefined);
  priority = () => optionOf(MediaPriorityOptions, this.request()?.priority);
  shootType = () => optionOf(MediaShootTypeOptions, this.request()?.shootType);
  taskStatus = (s: number) => optionOf(MediaEditTaskStatusOptions, s);

  canUpload = computed(() => this.request()?.status === MediaRequestStatus.EditingDone
    && this.menuStore.hasPermission(ContentKeyEnum.MediaRequest, PermissionEnum.Write));
  canSendOnboard = computed(() => this.request()?.status === MediaRequestStatus.MediaUploaded
    && this.menuStore.hasPermission(ContentKeyEnum.MediaRequest, PermissionEnum.Write));
  canOnboard = computed(() => this.request()?.status === MediaRequestStatus.MediaUploaded
    && this.menuStore.hasPermission(ContentKeyEnum.Onboard, PermissionEnum.Write));

  /** Photos/video are saved by the existing property media dialog; saving them moves the request to "Media uploaded" on the server. */
  uploadMedia() {
    const r = this.request();
    if (!r) return;
    this.http.get<ApiResponse<{ mediaFiles: any[] }>>(`${environment.apiBaseUrl}/product/details?propertyId=${r.productId}`).subscribe(res => {
      this.dialogService.open(PropertyMedia, { closable: false, data: { propertyId: r.productId, mediaData: res.data?.mediaFiles } })
        ?.onClose.subscribe(() => this.detail.reload());
    });
  }

  sendOnboardRequest() {
    const r = this.request();
    if (r) this.dialogService.open(OnboardRequest, { closable: false, data: { propertyId: r.productId } })?.onClose.subscribe(() => this.detail.reload());
  }

  onboard() {
    const r = this.request();
    if (r) this.dialogService.open(OnboardApprove, { closable: false, data: { propertyId: r.productId } })?.onClose.subscribe(() => this.detail.reload());
  }

  close() {
    this.ref.close();
  }
}
