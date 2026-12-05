import { Component, EventEmitter, Input, Output, TemplateRef, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ButtonModule } from 'primeng/button';
import { Skeleton } from 'primeng/skeleton';
import { DialogService } from 'primeng/dynamicdialog';

import {
  MediaEditKind,
  MediaEditTaskStatus,
  MediaEditTaskStatusOptions,
  MediaPriorityOptions,
  MediaRequestListItem,
  MediaShootTypeOptions,
  MediaStatusOptions,
  optionOf,
  propertyLabel,
  propertySize,
  propertyTypeLabel
} from '@/media/models/media.model';
import { openMediaPropertyInfo } from '../media-dialogs';

/**
 * The list every media screen shares: property, priority, shoot type, stage, dates, people, editing progress.
 * Each screen projects its own row actions through [actions] (a template receiving the row as $implicit).
 */
@Component({
  selector: 'app-media-request-table',
  imports: [CommonModule, TableModule, TagModule, TooltipModule, ButtonModule, Skeleton],
  providers: [DialogService],
  templateUrl: './media-request-table.html'
})
export class MediaRequestTable {
  @Input() rows: MediaRequestListItem[] = [];
  @Input() loading = false;
  @Input() actions?: TemplateRef<{ $implicit: MediaRequestListItem }>;
  @Input() emptyMessage = 'Nothing here right now.';
  @Output() view = new EventEmitter<MediaRequestListItem>();

  /** Phones show cards, 15 at a time; the desktop table has its own paginator. */
  private readonly pageSize = 15;
  mobileLimit = signal(this.pageSize);
  showMore() {
    this.mobileLimit.update((n) => n + this.pageSize);
  }

  editKind = MediaEditKind;
  taskStatus = MediaEditTaskStatus;
  propertyLabel = propertyLabel;
  propertySize = propertySize;
  propertyTypeLabel = propertyTypeLabel;
  private dialogService = inject(DialogService);

  /** The PI code link shows the property's basic info; the row and the eye open the request itself. */
  openInfo(r: MediaRequestListItem) {
    openMediaPropertyInfo(this.dialogService, r.productId, r.piCode);
  }

  status = (r: MediaRequestListItem) => optionOf(MediaStatusOptions, r.status);
  priority = (r: MediaRequestListItem) => optionOf(MediaPriorityOptions, r.priority);
  shootType = (r: MediaRequestListItem) => optionOf(MediaShootTypeOptions, r.shootType);
  taskStatusOption = (s: MediaEditTaskStatus) => optionOf(MediaEditTaskStatusOptions, s);
}
