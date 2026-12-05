import { Component, effect, inject, OnDestroy, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { MessageModule } from 'primeng/message';
import { AutoComplete, AutoCompleteCompleteEvent } from 'primeng/autocomplete';
import { SelectButton } from 'primeng/selectbutton';
import { TextareaModule } from 'primeng/textarea';

import { ApiResponse } from '@/store/master/master.interface';
import {
  MediaPriority,
  MediaPriorityOptions,
  MediaPropertyOption,
  MediaRequestDetail,
  MediaRequestKind,
  MediaShootType,
  MediaShootTypeOptions
} from '@/media/models/media.model';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { apiErrorMessage, MediaService } from '@/media/services/media.service';

/** Create a shoot request, or edit one that is still waiting for approval (config.data.request). */
@Component({
  selector: 'app-media-request-form',
  imports: [CommonModule, FormsModule, ButtonModule, DatePickerModule, MessageModule, AutoComplete, SelectButton, TextareaModule, BdtAmountPipe],
  templateUrl: './request-form.html'
})
export class RequestForm implements OnDestroy {
  private mediaService = inject(MediaService);
  private messageService = inject(MessageService);
  ref = inject(DynamicDialogRef);
  config = inject(DynamicDialogConfig);

  private editId: number | undefined = this.config.data?.requestId;
  editing: MediaRequestDetail | undefined;

  /** Opened from a property (follow-up list / media tab): the property is fixed, no search needed. */
  presetProductId: number | undefined = this.config.data?.productId;
  presetLabel: string = this.config.data?.productLabel ?? `Property #${this.config.data?.productId}`;

  priorityOptions = MediaPriorityOptions;
  shootTypeOptions = MediaShootTypeOptions;

  productId: number | null = null;
  /** What the property box holds: the chosen property, or the text being typed. */
  selectedProperty: MediaPropertyOption | string | null = null;
  /** Phones get the date picker as a centred pop-up instead of a small drop-down. */
  isMobile = typeof window !== 'undefined' && window.matchMedia('(max-width: 640px)').matches;
  priority: MediaPriority = MediaPriority.Medium;
  shootType: MediaShootType = MediaShootType.Both;
  preferredDate: Date | null = null;
  planNote = '';
  remarks = '';
  minDate = new Date();

  private existing = httpResource<ApiResponse<MediaRequestDetail>>(() =>
    this.editId ? this.mediaService.detailUrl(this.editId) : undefined
  );

  constructor() {
    if (this.presetProductId) this.productId = this.presetProductId;
    if (this.config.data?.preferredDate) this.preferredDate = new Date(this.config.data.preferredDate);
    effect(() => {
      const r = this.existing.value()?.data;
      if (!r || this.editing) return;
      this.editing = r;
      this.productId = r.productId;
      this.priority = r.priority;
      this.shootType = r.shootType;
      this.preferredDate = new Date(r.preferredDate);
      this.planNote = r.planNote ?? '';
      this.remarks = r.remarks ?? '';
    });
  }

  saving = false;
  submitted = false;

  private search = signal('');
  private searchTimer?: ReturnType<typeof setTimeout>;

  /** Shoot = new shoot request; EditOnly = the shoot is already done, ask the editors to (re-)edit it. */
  kind = signal<MediaRequestKind>(MediaRequestKind.Shoot);
  kindOptions = [
    { label: 'New shoot', value: MediaRequestKind.Shoot, icon: 'pi pi-camera' },
    { label: 'Edit existing media', value: MediaRequestKind.EditOnly, icon: 'pi pi-pencil' }
  ];

  get isEditOnly(): boolean {
    return this.kind() === MediaRequestKind.EditOnly;
  }

  setKind(kind: MediaRequestKind) {
    if (kind === this.kind()) return;
    this.kind.set(kind); // same property list for both kinds, so the selected property stays
  }

  properties = httpResource<ApiResponse<MediaPropertyOption[]>>(() =>
    this.editId || this.presetProductId ? undefined : this.mediaService.propertiesUrl(this.search())
  );

  /** Suggestions shown in the box. Kept while a new search loads so the list does not blink empty. */
  suggestions = signal<MediaPropertyOption[]>([]);
  private syncSuggestions = effect(() => {
    const rows = this.properties.value()?.data;
    if (rows) this.suggestions.set(rows);
  });

  /** The server does the searching (PI code, listing id, type, house, road, area), so no filtering happens in the browser. */
  onSearch(event: AutoCompleteCompleteEvent) {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.search.set((event.query ?? '').trim()), 250);
  }

  onPropertyChange(value: MediaPropertyOption | string | null) {
    this.productId = value && typeof value === 'object' ? value.id : null;
  }

  /** Asking price comes as free text ("12500000", "1,25,00,000") – reduce to a number for the Cr/Lac pipe. */
  priceNumber(value?: string | null): number {
    return Number((value ?? '').replace(/[^\d.]/g, '')) || 0;
  }

  /** Copy a PI code / listing id without selecting the dropdown option underneath. */
  copyCode(event: Event, value: string | number) {
    event.stopPropagation();
    event.preventDefault();
    navigator.clipboard?.writeText(String(value)).then(
      () => this.messageService.add({ severity: 'success', summary: 'Copied', detail: String(value), life: 1500 }),
      () => this.messageService.add({ severity: 'warn', summary: 'Copy failed', life: 2000 })
    );
  }

  get valid(): boolean {
    return !!this.productId && !!this.preferredDate && !!this.priority && !!this.shootType;
  }

  save() {
    this.submitted = true;
    if (!this.valid) return;
    this.saving = true;

    const body = {
      kind: this.kind(),
      priority: this.priority,
      shootType: this.shootType,
      planNote: this.planNote?.trim() || undefined,
      preferredDate: this.preferredDate!.getTime(),
      remarks: this.remarks?.trim() || undefined
    };

    const call = this.editing
      ? this.mediaService.update(this.editing.id, body)
      : this.mediaService.create({ ...body, productId: this.productId! });

    call.subscribe({
      next: (res) => {
        this.saving = false;
        this.messageService.add({
          severity: 'success',
          summary: this.editing ? 'Updated' : 'Requested',
          detail: this.editing ? 'Shoot request updated.' : this.isEditOnly ? 'Edit request sent to the photo / video editors.' : 'Shoot request sent for approval.'
        });
        this.ref.close(res.data);
      },
      error: (err) => {
        this.saving = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }

  close() {
    this.ref.close();
  }

  ngOnDestroy(): void {
    clearTimeout(this.searchTimer);
  }
}
