import { Component, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { Select } from 'primeng/select';
import { SelectButton } from 'primeng/selectbutton';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { TooltipModule } from 'primeng/tooltip';

import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import {
  CalendarPhase, MediaCalendarEvent, MediaEditKind, MediaEditTaskStatus, MediaPriorityOptions, MediaRequestListItem, MediaRequestStatus,
  MediaShootTypeOptions, MediaStatusOptions, MediaWorkKind, MediaWorkKindOptions, goesToSeo, isTeamWork, optionOf, propertyLabel, UserRef
} from '@/media/models/media.model';
import { ProductPicker } from '@/shared/components/product-picker/product-picker';
import { apiErrorMessage, MediaService } from '@/media/services/media.service';
import { openMediaDetail, openMediaRequestForm } from '../media-dialogs';

type AddMode = 'request' | 'shoot' | 'edit' | 'work';
interface Day { date: Date; inMonth: boolean; isToday: boolean; events: MediaCalendarEvent[]; }

const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());

const TEAM_TONE: Record<number, string> = {
  [MediaWorkKind.Design]: 'bg-pink-100 text-pink-800 dark:bg-pink-900/40 dark:text-pink-200',
  [MediaWorkKind.Content]: 'bg-amber-100 text-amber-800 dark:bg-amber-900/40 dark:text-amber-200',
  [MediaWorkKind.Social]: 'bg-sky-100 text-sky-800 dark:bg-sky-900/40 dark:text-sky-200',
  [MediaWorkKind.Ads]: 'bg-emerald-100 text-emerald-800 dark:bg-emerald-900/40 dark:text-emerald-200',
  [MediaWorkKind.Live]: 'bg-red-100 text-red-800 dark:bg-red-900/40 dark:text-red-200',
  [MediaWorkKind.Planning]: 'bg-indigo-100 text-indigo-800 dark:bg-indigo-900/40 dark:text-indigo-200',
  [MediaWorkKind.Coordination]: 'bg-slate-200 text-slate-800 dark:bg-slate-700/60 dark:text-slate-200',
  [MediaWorkKind.Other]: 'bg-stone-200 text-stone-800 dark:bg-stone-700/60 dark:text-stone-200'
};

const PHASES: { value: CalendarPhase; label: string; severity: 'warn' | 'info' | 'success'; icon: string }[] = [
  { value: 'pending', label: 'Pending', severity: 'warn', icon: 'pi pi-hourglass' },
  { value: 'working', label: 'Working', severity: 'info', icon: 'pi pi-spinner' },
  { value: 'done', label: 'Done', severity: 'success', icon: 'pi pi-check-circle' }
];

/**
 * Month view of everything the media team does: property shoot requests (also while still waiting for approval),
 * editing windows and other planned work (branding videos, an editor's own projects). Every entry shows its phase
 * (pending / working / done) and opens a details card. Click a day to add to it, depending on the role.
 */
@Component({
  selector: 'app-media-calendar',
  imports: [
    CommonModule, FormsModule, ButtonModule, DatePickerModule, DialogModule, DynamicDialogModule, InputTextModule, MessageModule,
    Select, SelectButton, TagModule, TextareaModule, TooltipModule, ProductPicker
  ],
  providers: [DialogService],
  templateUrl: './media-calendar.html'
})
export class MediaCalendar {
  /** Phones get the date picker as a centred pop-up and the month as a day-by-day list. */
  isMobile = typeof window !== 'undefined' && window.matchMedia('(max-width: 640px)').matches;

  private mediaService = inject(MediaService);
  private messageService = inject(MessageService);
  private dialogService = inject(DialogService);
  menuStore = inject(MenuStore);
  userRoleStore = inject(UserRoleStore);

  weekdays = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
  phases = PHASES;
  month = signal(new Date(new Date().getFullYear(), new Date().getMonth(), 1));

  // Filters
  shownPhases = signal<CalendarPhase[]>(['pending', 'working', 'done']);
  showShoots = signal(true);
  showEdits = signal(true);
  showWork = signal(true);
  onlyMine = signal(false);
  /** Whose work to look at (the whole team calendar by default). */
  personFilter = signal<number | null>(null);

  private can = (key: string) => this.menuStore.hasPermission(key, PermissionEnum.Write);
  canRequest = computed(() => this.can(ContentKeyEnum.MediaRequest));
  canShoot = computed(() => this.can(ContentKeyEnum.MediaShootApproval));
  canEditPhoto = computed(() => this.can(ContentKeyEnum.MediaEditPhoto));
  canEditVideo = computed(() => this.can(ContentKeyEnum.MediaEditVideo));

  /** Kinds of free-standing work this user may plan (server decides from the same permissions). */
  private workKinds = httpResource<ApiResponse<{ kinds: number[]; manager: boolean }>>(() => this.mediaService.workKindsUrl());
  myWorkKinds = computed(() => this.workKinds.value()?.data?.kinds ?? []);
  /** Managers plan team work for other people; everyone else plans their own. */
  isManager = computed(() => !!this.workKinds.value()?.data?.manager);
  workKindOptions = computed(() => MediaWorkKindOptions.filter(o => this.myWorkKinds().includes(o.value)));
  canPlanWork = computed(() => this.workKindOptions().length > 0);
  canAny = computed(() => this.canRequest() || this.canShoot() || this.canEditPhoto() || this.canEditVideo() || this.canPlanWork());

  /** The 6-week grid that contains the month. */
  range = computed(() => {
    const m = this.month();
    const first = new Date(m.getFullYear(), m.getMonth(), 1);
    const from = new Date(first);
    from.setDate(1 - first.getDay());
    const to = new Date(from);
    to.setDate(from.getDate() + 42);
    return { from, to };
  });

  events = httpResource<ApiResponse<MediaCalendarEvent[]>>(() =>
    this.mediaService.calendarUrl(this.range().from.getTime(), this.range().to.getTime() - 1));

  private visible = computed(() => {
    const me = this.userRoleStore.user();
    const phases = this.shownPhases();
    return (this.events.value()?.data ?? []).filter(e =>
      phases.includes(e.phase) &&
      (e.type === 'shoot' ? this.showShoots() : e.type === 'edit' ? this.showEdits() : this.showWork()) &&
      (!this.onlyMine() || (me && (e.assigneeId === me.id || e.assigneeName === me.name))) &&
      (!this.personFilter() || e.assigneeId === this.personFilter()));
  });

  /** People who have something on the calendar this month, for the person filter. */
  peopleInView = computed(() => {
    const seen = new Map<number, string>();
    (this.events.value()?.data ?? []).forEach(e => { if (e.assigneeId && e.assigneeName) seen.set(e.assigneeId, e.assigneeName); });
    return [...seen].map(([id, name]) => ({ id, name })).sort((a, b) => a.name.localeCompare(b.name));
  });

  firstName = (name?: string | null) => (name ?? '').trim().split(/\s+/)[0];

  /** Counts per phase for the filter chips (ignoring the phase filter itself). */
  phaseCounts = computed(() => {
    const c: Record<CalendarPhase, number> = { pending: 0, working: 0, done: 0 };
    (this.events.value()?.data ?? []).forEach(e => c[e.phase]++);
    return c;
  });

  days = computed<Day[]>(() => {
    const { from } = this.range();
    const m = this.month().getMonth();
    const today = startOfDay(new Date()).getTime();
    const all = this.visible();
    return Array.from({ length: 42 }, (_, i) => {
      const date = new Date(from);
      date.setDate(from.getDate() + i);
      const s = startOfDay(date).getTime();
      const e = s + 86400000;
      return {
        date, inMonth: date.getMonth() === m, isToday: s === today,
        events: all.filter(ev => ev.start < e && (ev.end ?? ev.start) >= s).sort((a, b) => a.start - b.start)
      };
    });
  });

  title = computed(() => this.month().toLocaleDateString('en-GB', { month: 'long', year: 'numeric' }));

  constructor() {
    this.menuStore.load();
    this.userRoleStore.load();
  }

  shift(n: number) {
    const m = this.month();
    this.month.set(new Date(m.getFullYear(), m.getMonth() + n, 1));
  }

  today() {
    const t = new Date();
    this.month.set(new Date(t.getFullYear(), t.getMonth(), 1));
  }

  togglePhase(p: CalendarPhase) {
    const cur = this.shownPhases();
    this.shownPhases.set(cur.includes(p) ? cur.filter(x => x !== p) : [...cur, p]);
  }

  // ── Look of an entry ─────────────────────────────────────────────────────
  eventClass(e: MediaCalendarEvent): string {
    const colour = e.type === 'shoot' ? 'bg-blue-100 text-blue-800 dark:bg-blue-900/40 dark:text-blue-200'
      : (e.kind === MediaEditKind.Photo || e.workKind === MediaWorkKind.PhotoEdit) ? 'bg-violet-100 text-violet-800 dark:bg-violet-900/40 dark:text-violet-200'
        : e.type === 'work' && e.workKind === MediaWorkKind.Shoot ? 'bg-teal-100 text-teal-800 dark:bg-teal-900/40 dark:text-teal-200'
          : e.type === 'work' && isTeamWork(e.workKind) ? (TEAM_TONE[e.workKind!] ?? TEAM_TONE[MediaWorkKind.Other])
            : 'bg-orange-100 text-orange-800 dark:bg-orange-900/40 dark:text-orange-200';
    const phase = e.phase === 'done' ? 'opacity-60 line-through'
      : e.phase === 'pending' ? 'border border-dashed border-current' : 'border border-transparent';
    return `${colour} ${phase}`;
  }

  eventIcon = (e: MediaCalendarEvent) =>
    e.phase === 'done' ? 'pi pi-check-circle'
      : e.type === 'shoot' || e.workKind === MediaWorkKind.Shoot ? 'pi pi-camera'
        : e.type === 'work' && isTeamWork(e.workKind) ? (MediaWorkKindOptions.find(o => o.value === e.workKind)?.icon ?? 'pi pi-briefcase')
          : (e.kind === MediaEditKind.Photo) ? 'pi pi-image' : 'pi pi-video';

  phase = (p: CalendarPhase) => PHASES.find(x => x.value === p)!;
  typeLabel = (e: MediaCalendarEvent) =>
    e.type === 'shoot' ? 'Property shoot'
      : e.type === 'edit' ? (e.kind === MediaEditKind.Photo ? 'Photo editing' : 'Video editing')
        : (MediaWorkKindOptions.find(o => o.value === e.workKind)?.label ?? 'Other work');
  requestStatus = (e: MediaCalendarEvent) => optionOf(MediaStatusOptions, e.status);
  priorityOf = (e: MediaCalendarEvent) => optionOf(MediaPriorityOptions, e.priority);
  shootTypeOf = (e: MediaCalendarEvent) => optionOf(MediaShootTypeOptions, e.shootType ?? undefined);

  // ── Whole day ("+N more") ────────────────────────────────────────────────
  /** Phones: only the days of this month that have something planned, in date order. */
  agendaDays = computed(() => this.days().filter((d) => d.inMonth && d.events.length));

  dayList: Day | null = null;

  openMore(d: Day, ev: Event) {
    ev.stopPropagation();
    this.dayList = d;
  }

  openFromDay(e: MediaCalendarEvent) {
    this.dayList = null;
    this.selected = e;
  }

  addFromDay() {
    const d = this.dayList;
    this.dayList = null;
    if (d) this.openDay(d);
  }

  // ── Details card ─────────────────────────────────────────────────────────
  selected: MediaCalendarEvent | null = null;

  openEvent(e: MediaCalendarEvent, ev: Event) {
    ev.stopPropagation();
    this.selected = e;
  }

  openRequest() {
    const e = this.selected;
    if (!e?.requestId) return;
    this.selected = null;
    openMediaDetail(this.dialogService, e.requestId);
  }

  canManageWork(e: MediaCalendarEvent | null): boolean {
    if (!e || e.type !== 'work' || !e.workKind || !this.myWorkKinds().includes(e.workKind)) return false;
    // Team work belongs to its person (and whoever planned it); a manager can change any.
    return !isTeamWork(e.workKind) || this.isManager() || e.assigneeId === this.userRoleStore.user()?.id;
  }

  // "Mark done" pop-up: every kind takes an optional remark; photo edit / video edit / design also the Drive link
  // of the finished file (SEO posts from it) and the property it is about.
  doneOpen = false;
  doneSubmitted = false;
  doneProductId: number | null = null;
  doneLink = '';
  doneNote = '';
  goesToSeo = goesToSeo;
  /** Photo edits, video edits and designs show an optional Drive link field. */
  needsLink = (k?: MediaWorkKind | null) => goesToSeo(k);

  openDone() {
    const e = this.selected;
    if (!e?.workId) return;
    // reopened work keeps what was entered the first time
    this.doneProductId = e.productId ?? null;
    this.doneLink = e.outputLink ?? '';
    this.doneNote = e.doneNote ?? '';
    this.doneSubmitted = false;
    this.doneOpen = true;
  }

  /** The link is optional; when filled it must be a web address. */
  doneLinkValid(): boolean {
    const v = this.doneLink.trim();
    return !v || /^https?:\/\/\S+$/i.test(v);
  }

  saveDone() {
    const e = this.selected;
    if (!e?.workId) return;
    this.doneSubmitted = true;
    const seo = goesToSeo(e.workKind);
    const link = this.needsLink(e.workKind);
    if (link && !this.doneLinkValid()) return;
    this.setWorkStatus(3, 'Marked done.', {
      note: this.doneNote.trim() || null,
      ...(seo ? { productId: this.doneProductId, outputLink: link ? this.doneLink.trim() || null : null } : {})
    });
  }

  setWorkStatus(status: number, done: string, details?: { productId?: number | null; outputLink?: string | null; note?: string | null }) {
    const e = this.selected;
    if (!e?.workId) return;
    this.busy = true;
    this.mediaService.setWorkStatus(e.workId, status, details).subscribe({
      next: () => {
        this.busy = false;
        this.doneOpen = false;
        this.selected = null;
        this.messageService.add({ severity: 'success', summary: 'Updated', detail: done });
        this.events.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }

  // ── Add to a day ─────────────────────────────────────────────────────────
  addDay: Date | null = null;
  mode: AddMode = 'request';
  modes: { label: string; value: AddMode }[] = [];
  busy = false;
  submitted = false;

  shootTargetId: number | null = null;
  shootAt: Date | null = null;
  shooterId: number | null = null;
  editTaskId: number | null = null;
  estStart: Date | null = null;
  estEnd: Date | null = null;

  // Other work
  editingWorkId: number | null = null;
  workTitle = '';
  workNote = '';
  workKind: MediaWorkKind | null = null;
  workStart: Date | null = null;
  workEnd: Date | null = null;
  workPersonId: number | null = null;
  workQuantity: number | null = null;
  workHint = () => MediaWorkKindOptions.find(o => o.value === this.workKind)?.hint ?? '';

  private dayOpen = signal(false);
  private workKindSignal = signal<number | null>(null);

  waiting = httpResource<ApiResponse<MediaRequestListItem[]>>(() =>
    this.dayOpen() && this.canShoot()
      ? this.mediaService.listUrl({ statuses: [MediaRequestStatus.Requested, MediaRequestStatus.Scheduled, MediaRequestStatus.ReshootRequested] })
      : undefined);
  editable = httpResource<ApiResponse<MediaRequestListItem[]>>(() =>
    this.dayOpen() && (this.canEditPhoto() || this.canEditVideo())
      ? this.mediaService.listUrl({ statuses: [MediaRequestStatus.PiCodeAssigned, MediaRequestStatus.EditingScheduled] })
      : undefined);
  shooters = httpResource<ApiResponse<UserRef[]>>(() =>
    this.dayOpen() && this.canShoot() ? this.mediaService.assigneesUrl(ContentKeyEnum.MediaShootApproval) : undefined);
  workPeople = httpResource<ApiResponse<{ id: number; name: string }[]>>(() =>
    this.dayOpen() && this.workKindSignal() ? this.mediaService.workAssigneesUrl(this.workKindSignal()!) : undefined);

  shootOptions = computed(() => (this.waiting.value()?.data ?? []).map(r => ({
    id: r.id,
    request: r,
    label: `${propertyLabel(r)} — ${r.status === MediaRequestStatus.Requested ? 'new' : r.status === MediaRequestStatus.Scheduled ? 'move' : 're-shoot'}`
  })));

  editOptions = computed(() => (this.editable.value()?.data ?? []).flatMap(r => r.editTasks
    .filter(t => t.status !== MediaEditTaskStatus.Done)
    .filter(t => t.kind === MediaEditKind.Photo ? this.canEditPhoto() : this.canEditVideo())
    .filter(t => !t.assignee || t.assignee.id === this.userRoleStore.user()?.id)
    .map(t => ({ id: t.id, label: `${propertyLabel(r)} — ${t.kind === MediaEditKind.Photo ? 'photo' : 'video'} editing` }))));

  onWorkKind(kind: MediaWorkKind | null) {
    this.workKind = kind;
    this.workKindSignal.set(kind);
  }

  private buildModes() {
    this.modes = [
      ...(this.canRequest() ? [{ label: 'New shoot request', value: 'request' as AddMode }] : []),
      ...(this.canShoot() ? [{ label: 'Schedule a request', value: 'shoot' as AddMode }] : []),
      ...(this.canEditPhoto() || this.canEditVideo() ? [{ label: 'Editing time', value: 'edit' as AddMode }] : []),
      ...(this.canPlanWork() ? [{ label: 'Other work', value: 'work' as AddMode }] : [])
    ];
  }

  openDay(d: Day) {
    if (!this.canAny()) return;
    this.buildModes();
    if (!this.modes.length) return;
    this.addDay = d.date;
    this.mode = this.modes[0].value;
    this.submitted = false;
    const at = (h: number) => new Date(d.date.getFullYear(), d.date.getMonth(), d.date.getDate(), h);
    this.shootAt = at(10);
    this.estStart = at(10);
    this.estEnd = at(17);
    this.shootTargetId = null;
    this.editTaskId = null;
    this.shooterId = this.userRoleStore.user()?.id ?? null;
    this.editingWorkId = null;
    this.workTitle = '';
    this.workNote = '';
    this.workStart = at(10);
    this.workEnd = at(17);
    this.workPersonId = this.userRoleStore.user()?.id ?? null;
    this.workQuantity = null;
    this.onWorkKind(this.workKindOptions()[0]?.value ?? null);
    this.dayOpen.set(true);
  }

  editWork() {
    const e = this.selected;
    if (!e?.workId) return;
    this.buildModes();
    this.selected = null;
    this.addDay = new Date(e.start);
    this.modes = [{ label: 'Edit planned work', value: 'work' }];
    this.mode = 'work';
    this.submitted = false;
    this.editingWorkId = e.workId;
    this.workTitle = e.title;
    this.workNote = e.description ?? '';
    this.workStart = new Date(e.start);
    this.workEnd = e.end ? new Date(e.end) : null;
    this.workPersonId = e.assigneeId ?? null;
    this.workQuantity = e.quantity ?? null;
    this.onWorkKind(e.workKind ?? null);
    this.dayOpen.set(true);
  }

  close() {
    this.addDay = null;
    this.dayOpen.set(false);
  }

  newRequest() {
    const d = this.addDay!;
    const at = new Date(d.getFullYear(), d.getMonth(), d.getDate(), 10).getTime();
    this.close();
    openMediaRequestForm(this.dialogService, undefined, undefined, at)?.onClose.subscribe(res => res && this.events.reload());
  }

  save() {
    this.submitted = true;
    let call;
    if (this.mode === 'shoot') {
      const opt = this.shootOptions().find(o => o.id === this.shootTargetId);
      if (!opt || !this.shootAt) return;
      call = opt.request.status === MediaRequestStatus.Requested
        ? this.mediaService.approve(opt.id, this.shootAt.getTime(), this.shooterId, null)
        : this.mediaService.reschedule(opt.id, this.shootAt.getTime(), 'Moved from the calendar');
    } else if (this.mode === 'work') {
      if (!this.workTitle.trim() || !this.workKind || !this.workStart) return;
      if (this.workEnd && this.workEnd <= this.workStart) return;
      const body = {
        title: this.workTitle.trim(),
        description: this.workNote.trim() || null,
        kind: this.workKind,
        startAt: this.workStart.getTime(),
        endAt: this.workEnd?.getTime() ?? null,
        quantity: this.workQuantity && this.workQuantity > 0 ? Math.round(this.workQuantity) : null,
        assigneeId: this.workPersonId
      };
      call = this.editingWorkId ? this.mediaService.updateWork(this.editingWorkId, body) : this.mediaService.createWork(body);
    } else {
      if (!this.editTaskId || !this.estStart || !this.estEnd || this.estEnd <= this.estStart) return;
      call = this.mediaService.estimate(this.editTaskId, this.estStart.getTime(), this.estEnd.getTime());
    }
    this.busy = true;
    call.subscribe({
      next: () => {
        this.busy = false;
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'The calendar is updated.' });
        this.close();
        this.events.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }
}
