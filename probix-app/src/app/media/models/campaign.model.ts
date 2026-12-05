import { AdCampaignStatus, MediaOption, MediaRequestStatus, UserRef } from './media.model';

// Mirrors ProBix.Entity.Media ad enums (ints).

export enum AdPlatform {
  Facebook = 1,
  Instagram = 2,
  Both = 3
}

export enum AdObjective {
  Leads = 1,
  Messages = 2,
  Traffic = 3,
  Awareness = 4,
  Engagement = 5
}

export enum AdBudgetType {
  Daily = 1,
  Lifetime = 2
}

export enum AdGender {
  All = 0,
  Male = 1,
  Female = 2
}

export const AdCampaignStatusOptions: MediaOption<AdCampaignStatus>[] = [
  { label: 'Draft', value: AdCampaignStatus.Draft, severity: 'secondary', icon: 'pi pi-file' },
  { label: 'Planned', value: AdCampaignStatus.Planned, severity: 'info', icon: 'pi pi-calendar' },
  { label: 'Ready', value: AdCampaignStatus.ReadyToPublish, severity: 'info', icon: 'pi pi-check' },
  { label: 'Publishing', value: AdCampaignStatus.Publishing, severity: 'warn', icon: 'pi pi-spin pi-spinner' },
  { label: 'Live', value: AdCampaignStatus.Published, severity: 'success', icon: 'pi pi-megaphone' },
  { label: 'Paused', value: AdCampaignStatus.Paused, severity: 'warn', icon: 'pi pi-pause' },
  { label: 'Completed', value: AdCampaignStatus.Completed, severity: 'contrast', icon: 'pi pi-flag' },
  { label: 'Failed', value: AdCampaignStatus.Failed, severity: 'danger', icon: 'pi pi-exclamation-triangle' },
  { label: 'Cancelled', value: AdCampaignStatus.Cancelled, severity: 'secondary', icon: 'pi pi-times' }
];

export const AdPlatformOptions: MediaOption<AdPlatform>[] = [
  { label: 'Facebook', value: AdPlatform.Facebook, icon: 'pi pi-facebook' },
  { label: 'Instagram', value: AdPlatform.Instagram, icon: 'pi pi-instagram' },
  { label: 'Both', value: AdPlatform.Both, icon: 'pi pi-share-alt' }
];

export const AdObjectiveOptions: MediaOption<AdObjective>[] = [
  { label: 'Leads (instant form)', value: AdObjective.Leads },
  { label: 'Messages', value: AdObjective.Messages },
  { label: 'Website traffic', value: AdObjective.Traffic },
  { label: 'Awareness', value: AdObjective.Awareness },
  { label: 'Engagement', value: AdObjective.Engagement }
];

export const AdBudgetTypeOptions: MediaOption<AdBudgetType>[] = [
  { label: 'Daily', value: AdBudgetType.Daily },
  { label: 'Lifetime', value: AdBudgetType.Lifetime }
];

export const AdCtaOptions = [
  'LEARN_MORE', 'SIGN_UP', 'GET_QUOTE', 'CONTACT_US', 'CALL_NOW', 'SEND_MESSAGE', 'BOOK_NOW', 'APPLY_NOW'
].map(v => ({ label: v.replace(/_/g, ' ').toLowerCase().replace(/^\w/, c => c.toUpperCase()), value: v }));

/** Housing special ad category: Meta requires these, so the planner enforces them. */
export const HOUSING_MIN_RADIUS_KM = 15;
export const HOUSING_AGE_MIN = 18;
export const HOUSING_AGE_MAX = 65;

export interface AdLocationTarget {
  key?: string | null;
  name: string;
  type: 'city' | 'region' | 'country' | 'custom';
  radiusKm: number;
}

/** Publish modes (AdPublishMode). */
export enum AdPublishMode {
  Manual = 1,
  Api = 2
}

/** What the panel can do with Meta right now (GET ad-campaign/meta/config). */
export interface AdMetaConfig {
  insights: boolean;
  /** Server settings still empty (token, ad account id, page id). */
  missing: string[];
  /** Ad account currency; budgets and spend are in it. */
  currency: string;
  /** Configured 1 USD = n BDT estimate; null when not set. */
  usdToBdt?: number | null;
  apiVersion: string;
}

/** Meta targeting search hit: interests carry id, locations carry key + type. */
export interface MetaTargetingOption {
  id?: string | null;
  key?: string | null;
  name: string;
  type?: string | null;
  description?: string | null;
}

export interface MetaLeadForm {
  id: string;
  name: string;
  status?: string | null;
}

export interface AdInterestTarget {
  id?: string | null;
  name: string;
}

export interface AdCampaignListItem {
  id: number;
  /** Null for an ad imported from Meta that no property is attached to yet. */
  requestId?: number | null;
  productId?: number | null;
  /** plan = planned in Probix, meta = imported from the Meta ad account */
  source: 'plan' | 'meta';
  currency?: string | null;
  cta?: string | null;
  metaCampaignName?: string | null;
  metaAdSetName?: string | null;
  linkClicks: number;
  results: number;
  piCode?: string | null;
  houseNo?: string | null;
  road?: string | null;
  areaName?: string | null;
  requestStatus?: MediaRequestStatus | null;
  editingReadyAt?: number | null;
  name: string;
  platform: AdPlatform;
  objective: AdObjective;
  budgetType: AdBudgetType;
  budgetAmount: number;
  plannedStartAt?: number | null;
  plannedEndAt?: number | null;
  status: AdCampaignStatus;
  publishMode?: number | null;
  metaAdId?: string | null;
  metaEffectiveStatus?: string | null;
  lastError?: string | null;
  publishedAt?: number | null;
  lastSyncedAt?: number | null;
  createdBy?: UserRef | null;
  createdAt: number;
  spend: number;
  impressions: number;
  clicks: number;
  metaLeads: number;
  queries: number;
  crmLeads: number;
  /** Call-center person who follows up this ad's queries (null = anyone). */
  queryAssigneeId?: number | null;
  /** All call-center people who follow up this ad's queries (empty = anyone). */
  queryAssigneeIds?: number[];
  /** What leads made from this ad's queries are: purpose 1 sell / 2 rent / 3 land, property type, area (null = not set). */
  queryPurpose?: number | null;
  queryPropertyTypeId?: number | null;
  queryAreaId?: number | null;
  /** What this ad's form collects: 1 buyers (form queries), 2 owners who want to list a property (Owner Follow-up). */
  leadGoal?: number;
}

export interface AdCampaignDetail extends AdCampaignListItem {
  locations: AdLocationTarget[];
  ageMin?: number | null;
  ageMax?: number | null;
  gender: AdGender;
  interests: AdInterestTarget[];
  audienceNote?: string | null;
  primaryText?: string | null;
  headline?: string | null;
  description?: string | null;
  imageIds: number[];
  videoLink?: string | null;
  leadFormId?: string | null;
  metaCampaignId?: string | null;
  metaAdSetId?: string | null;
}

export interface AdCampaignSave {
  requestId?: number;
  name: string;
  platform: AdPlatform;
  objective: AdObjective;
  budgetType: AdBudgetType;
  budgetAmount: number;
  plannedStartAt?: number | null;
  plannedEndAt?: number | null;
  locations: AdLocationTarget[];
  ageMin?: number | null;
  ageMax?: number | null;
  gender: AdGender;
  interests: AdInterestTarget[];
  audienceNote?: string | null;
  primaryText?: string | null;
  headline?: string | null;
  description?: string | null;
  cta?: string | null;
  imageIds: number[];
  videoLink?: string | null;
  leadFormId?: string | null;
}

/** A property an imported ad can be attached to (any property, not only those in the media workflow). */
export interface AdPropertyOption {
  productId: number;
  piCode?: string | null;
  label: string;
}

export interface AdPlanningOption {
  requestId: number;
  productId: number;
  label: string;
  piCode?: string | null;
  status: MediaRequestStatus;
  editingReadyAt?: number | null;
  campaignCount: number;
}

export interface AdPerformanceDay {
  date: number; // yyyyMMdd
  impressions: number;
  reach: number;
  clicks: number;
  ctr: number;
  spend: number;
  leads: number;
  costPerLead?: number | null;
  cpc: number;
  cpm: number;
  linkClicks: number;
  messages: number;
  results: number;
  costPerResult?: number | null;
}

export interface AdCampaignLead {
  leadId: number;
  clientName?: string | null;
  phone?: string | null;
  createdAt: number;
}

export interface AdCampaignQuery {
  id: number;
  clientName?: string | null;
  phone?: string | null;
  receivedAt: number;
  /** 1 open, 2 became a lead, 3 junk */
  status: number;
  /** 1 normal, 2 prospect, 3 high prospect */
  stage?: number | null;
  assigneeName?: string | null;
}

export interface AdPerformance {
  days: AdPerformanceDay[];
  spend: number;
  impressions: number;
  reach: number;
  clicks: number;
  ctr?: number | null;
  metaLeads: number;
  crmLeads: number;
  costPerLead?: number | null;
  queries: number;
  queriesOpen: number;
  queriesJunk: number;
  costPerQuery?: number | null;
  queryRows: AdCampaignQuery[];
  currency: string;
  usdToBdt?: number | null;
  cpc?: number | null;
  cpm?: number | null;
  avgFrequency?: number | null;
  linkClicks: number;
  messages: number;
  results: number;
  costPerResult?: number | null;
  cta?: string | null;
  leads: AdCampaignLead[];
  lastSyncedAt?: number | null;
  syncConfigured: boolean;
}

/** 20261020 → Date */
export function fromYmd(ymd: number): Date {
  return new Date(Math.floor(ymd / 10000), Math.floor(ymd / 100) % 100 - 1, ymd % 100);
}
