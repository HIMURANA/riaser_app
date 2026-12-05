// Mirrors ProBix.Entity.Media enums (stored as ints — keep values identical to the API).

export enum MediaRequestStatus {
  Requested = 1,
  Scheduled = 2,
  ShootDone = 3,
  PiCodeAssigned = 4,
  EditingScheduled = 5,
  EditingDone = 6,
  MediaUploaded = 7,
  Completed = 8,
  ReshootRequested = 20,
  Rejected = 90,
  Cancelled = 91
}

export enum MediaPriority {
  Low = 1,
  Medium = 2,
  High = 3,
  Urgent = 4
}

export enum MediaShootType {
  Photo = 1,
  Video = 2,
  Both = 3
}

export enum MediaEditKind {
  Photo = 1,
  Video = 2
}

export enum MediaEditTaskStatus {
  Pending = 1,
  Scheduled = 2,
  Done = 3
}

export enum AdCampaignStatus {
  Draft = 1,
  Planned = 2,
  ReadyToPublish = 3,
  Publishing = 4,
  Published = 5,
  Paused = 6,
  Completed = 7,
  Failed = 8,
  Cancelled = 9
}

export type TagSeverity = 'success' | 'secondary' | 'info' | 'warn' | 'danger' | 'contrast';

export interface MediaOption<T> {
  label: string;
  value: T;
  severity?: TagSeverity;
  icon?: string;
}

export const MediaStatusOptions: MediaOption<MediaRequestStatus>[] = [
  { label: 'Requested', value: MediaRequestStatus.Requested, severity: 'info', icon: 'pi pi-inbox' },
  { label: 'Scheduled', value: MediaRequestStatus.Scheduled, severity: 'info', icon: 'pi pi-calendar' },
  { label: 'Shoot Done', value: MediaRequestStatus.ShootDone, severity: 'secondary', icon: 'pi pi-camera' },
  { label: 'PI Code Assigned', value: MediaRequestStatus.PiCodeAssigned, severity: 'secondary', icon: 'pi pi-qrcode' },
  { label: 'Editing', value: MediaRequestStatus.EditingScheduled, severity: 'warn', icon: 'pi pi-pencil' },
  { label: 'Editing Done', value: MediaRequestStatus.EditingDone, severity: 'success', icon: 'pi pi-check' },
  { label: 'Media Uploaded', value: MediaRequestStatus.MediaUploaded, severity: 'success', icon: 'pi pi-upload' },
  { label: 'Completed', value: MediaRequestStatus.Completed, severity: 'success', icon: 'pi pi-check-circle' },
  { label: 'Re-shoot', value: MediaRequestStatus.ReshootRequested, severity: 'danger', icon: 'pi pi-replay' },
  { label: 'Rejected', value: MediaRequestStatus.Rejected, severity: 'danger', icon: 'pi pi-ban' },
  { label: 'Cancelled', value: MediaRequestStatus.Cancelled, severity: 'contrast', icon: 'pi pi-times' }
];

export const MediaPriorityOptions: MediaOption<MediaPriority>[] = [
  { label: 'Low', value: MediaPriority.Low, severity: 'secondary' },
  { label: 'Medium', value: MediaPriority.Medium, severity: 'info' },
  { label: 'High', value: MediaPriority.High, severity: 'warn' },
  { label: 'Urgent', value: MediaPriority.Urgent, severity: 'danger' }
];

export const MediaShootTypeOptions: MediaOption<MediaShootType>[] = [
  { label: 'Photo', value: MediaShootType.Photo, icon: 'pi pi-image' },
  { label: 'Video', value: MediaShootType.Video, icon: 'pi pi-video' },
  { label: 'Photo & Video', value: MediaShootType.Both, icon: 'pi pi-camera' }
];

export const MediaEditTaskStatusOptions: MediaOption<MediaEditTaskStatus>[] = [
  { label: 'Needs estimate', value: MediaEditTaskStatus.Pending, severity: 'warn' },
  { label: 'Scheduled', value: MediaEditTaskStatus.Scheduled, severity: 'info' },
  { label: 'Done', value: MediaEditTaskStatus.Done, severity: 'success' }
];

export const OPEN_STATUSES: MediaRequestStatus[] = [
  MediaRequestStatus.Requested,
  MediaRequestStatus.Scheduled,
  MediaRequestStatus.ShootDone,
  MediaRequestStatus.PiCodeAssigned,
  MediaRequestStatus.EditingScheduled,
  MediaRequestStatus.EditingDone,
  MediaRequestStatus.MediaUploaded,
  MediaRequestStatus.ReshootRequested
];

/** Main pipeline steps shown in the detail stepper (re-shoot/rejected/cancelled are side states). */
export const MediaPipelineSteps: MediaOption<MediaRequestStatus>[] = [
  { label: 'Requested', value: MediaRequestStatus.Requested, icon: 'pi pi-inbox' },
  { label: 'Scheduled', value: MediaRequestStatus.Scheduled, icon: 'pi pi-calendar' },
  { label: 'Shot', value: MediaRequestStatus.ShootDone, icon: 'pi pi-camera' },
  { label: 'PI Code', value: MediaRequestStatus.PiCodeAssigned, icon: 'pi pi-qrcode' },
  { label: 'Editing', value: MediaRequestStatus.EditingScheduled, icon: 'pi pi-pencil' },
  { label: 'Edited', value: MediaRequestStatus.EditingDone, icon: 'pi pi-check' },
  { label: 'Uploaded', value: MediaRequestStatus.MediaUploaded, icon: 'pi pi-upload' },
  { label: 'Onboarded', value: MediaRequestStatus.Completed, icon: 'pi pi-check-circle' }
];

export function optionOf<T>(options: MediaOption<T>[], value: T | null | undefined): MediaOption<T> | undefined {
  return options.find(o => o.value === value);
}

export interface UserRef {
  id: number;
  name?: string;
  employeeId?: string;
  imgUrl?: string;
}

export interface MediaEditTask {
  id: number;
  requestId: number;
  kind: MediaEditKind;
  assignee?: UserRef | null;
  estStartAt?: number | null;
  estCompleteAt?: number | null;
  completedAt?: number | null;
  outputLink?: string | null;
  status: MediaEditTaskStatus;
  remarks?: string | null;
  isOverdue: boolean;
}

/** Shoot = full pipeline. EditOnly = shoot already done earlier; goes straight to the photo/video editors. */
export enum MediaRequestKind {
  Shoot = 1,
  EditOnly = 2
}

export interface MediaRequestListItem {
  id: number;
  kind?: MediaRequestKind;
  productId: number;
  piCode?: string | null;
  houseNo?: string | null;
  road?: string | null;
  areaName?: string | null;
  zoneName?: string | null;
  purpose: number;
  propertyTypeName?: string | null;
  size?: string | null;
  sizeUnit?: string | null;
  priority: MediaPriority;
  shootType: MediaShootType;
  status: MediaRequestStatus;
  preferredDate: number;
  scheduledDate?: number | null;
  shootDoneAt?: number | null;
  reshootCount: number;
  statusChangedAt: number;
  createdAt: number;
  requestedBy?: UserRef | null;
  assignee?: UserRef | null;
  editTasks: MediaEditTask[];
  isOverdue: boolean;
}

export interface MediaRequestLog {
  id: number;
  fromStatus?: MediaRequestStatus | null;
  toStatus: MediaRequestStatus;
  oldDate?: number | null;
  newDate?: number | null;
  reason?: string | null;
  note?: string | null;
  createdAt: number;
  createdBy?: UserRef | null;
}

export interface AdCampaignSummary {
  id: number;
  name: string;
  status: AdCampaignStatus;
  metaAdId?: string | null;
  plannedStartAt?: number | null;
  publishedAt?: number | null;
}

export interface MediaRequestDetail extends MediaRequestListItem {
  planNote?: string | null;
  remarks?: string | null;
  rawMediaLink?: string | null;
  followUpId?: number | null;
  logs: MediaRequestLog[];
  campaigns: AdCampaignSummary[];
}

export interface MediaPropertyOption {
  id: number;
  label: string;
  piCode?: string | null;
  purpose: number;
  areaName?: string | null;
  zoneName?: string | null;
  propertyType?: string | null;
  houseNo?: string | null;
  road?: string | null;
  size?: string | null;
  bedRoom?: string | null;
  askingPrice?: string | null;
}

export interface MediaListQuery {
  statuses?: MediaRequestStatus[];
  priority?: MediaPriority | null;
  mine?: boolean;
  includeClosed?: boolean;
  search?: string;
}

export interface MediaRequestCreate {
  productId: number;
  kind?: MediaRequestKind;
  priority: MediaPriority;
  shootType: MediaShootType;
  planNote?: string | null;
  preferredDate: number;
  remarks?: string | null;
}

export interface PiCodeCheck {
  code: string | null;
  valid: boolean;
  available: boolean;
  suggestion: string;
  message?: string;
}

/** Address as people say it: house, road, block / sector (zone), area. */
export function propertyLabel(r: Pick<MediaRequestListItem, 'houseNo' | 'road' | 'areaName'> & { zoneName?: string | null }): string {
  return [r.houseNo ? `House ${r.houseNo}` : null, r.road, r.zoneName, r.areaName].filter(Boolean).join(', ');
}

/** "Residential Flat" / "Commercial Shop". Older API builds sent the category as a number ("1 Flat"); spell it out. */
export function propertyTypeLabel(name?: string | null): string {
  return (name ?? '').replace(/^1 /, 'Residential ').replace(/^2 /, 'Commercial ');
}

/** Size with its unit, e.g. "1,200 sqft". Empty when the property has no size. */
export function propertySize(r: Pick<MediaRequestListItem, 'size' | 'sizeUnit'>): string {
  return r.size ? `${r.size} ${r.sizeUnit ?? ''}`.trim() : '';
}

export type CalendarPhase = 'pending' | 'working' | 'done';

/** Work planned on the calendar itself (no property request): MediaWorkKind. */
export enum MediaWorkKind {
  Shoot = 1,
  PhotoEdit = 2,
  VideoEdit = 3,
  Design = 4,
  Content = 5,
  Social = 6,
  Ads = 7,
  Live = 8,
  Planning = 9,
  Coordination = 10,
  Other = 11
}

/** Shoots and editing follow the media permissions; the rest is everyday team work any marketing member plans. */
export const isTeamWork = (k?: MediaWorkKind | null) => !!k && k >= MediaWorkKind.Design;

/** Work whose finished file SEO posts: marking it done asks for the Drive link and the property (API: MediaPublishService.GoesToSeo). */
export const goesToSeo = (k?: MediaWorkKind | null) => k === MediaWorkKind.PhotoEdit || k === MediaWorkKind.VideoEdit || k === MediaWorkKind.Design;

export const MediaWorkKindOptions = [
  { label: 'Shoot (branding, video…)', value: MediaWorkKind.Shoot, icon: 'pi pi-camera', hint: 'Flat video, reels, photography, land shoot with host, drone, branding or event shoot.' },
  { label: 'Photo editing', value: MediaWorkKind.PhotoEdit, icon: 'pi pi-image', hint: 'Editing property images.' },
  { label: 'Video editing', value: MediaWorkKind.VideoEdit, icon: 'pi pi-video', hint: 'Video editing, motion graphics, thumbnails for videos and lives.' },
  { label: 'Design', value: MediaWorkKind.Design, icon: 'pi pi-palette', hint: 'Static designs, campaign creatives, thumbnails, brochures, branding, educational and awareness posts.' },
  { label: 'Content writing', value: MediaWorkKind.Content, icon: 'pi pi-pencil', hint: 'Scripts, captions, copy and content shoot planning.' },
  { label: 'Posting & replies', value: MediaWorkKind.Social, icon: 'pi pi-comments', hint: 'Facebook group and Bikroy posts, replying to page messages and comments.' },
  { label: 'Ads, SEO & reports', value: MediaWorkKind.Ads, icon: 'pi pi-chart-line', hint: 'Meta and Google ads, SEO, analytics and performance reports.' },
  { label: 'Live session', value: MediaWorkKind.Live, icon: 'pi pi-video', hint: 'Property live, indoor or outdoor content live.' },
  { label: 'Planning', value: MediaWorkKind.Planning, icon: 'pi pi-map', hint: 'Marketing plans, content calendar, brand guidelines.' },
  { label: 'Calls, entry & coordination', value: MediaWorkKind.Coordination, icon: 'pi pi-phone', hint: 'Lead calls and follow-up, product entry and onboarding, client visits, meetings, events, PR.' },
  { label: 'Other', value: MediaWorkKind.Other, icon: 'pi pi-briefcase', hint: 'Anything else you spent time on.' }
];

/** One entry of the media calendar: a property shoot, an editing window, or other planned work. */
export interface MediaCalendarEvent {
  type: 'shoot' | 'edit' | 'work';
  phase: CalendarPhase;
  requestId: number;
  taskId?: number | null;
  workId?: number | null;
  workKind?: MediaWorkKind | null;
  quantity?: number | null;
  /** Work only, filled in when it was marked done: the property, the link of the finished file and the remark. */
  productId?: number | null;
  outputLink?: string | null;
  doneNote?: string | null;
  title: string;
  description?: string | null;
  piCode?: string | null;
  start: number;
  end?: number | null;
  status: MediaRequestStatus;
  priority: MediaPriority;
  kind?: MediaEditKind | null;
  shootType?: MediaShootType | null;
  assigneeId?: number | null;
  assigneeName?: string | null;
  requestedByName?: string | null;
  requestedAt?: number | null;
  preferredDate?: number | null;
  scheduledDate?: number | null;
  completedAt?: number | null;
  createdByName?: string | null;
  createdAt?: number | null;
}
