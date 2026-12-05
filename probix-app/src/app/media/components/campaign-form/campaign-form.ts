import { Component, computed, effect, inject, OnDestroy, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { MessageService } from 'primeng/api';
import { AutoComplete, AutoCompleteCompleteEvent, AutoCompleteSelectEvent } from 'primeng/autocomplete';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DividerModule } from 'primeng/divider';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { Select, SelectFilterEvent } from 'primeng/select';
import { SelectButton } from 'primeng/selectbutton';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';

import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import { FileType, ProductDetailsResponse } from '@/product/models/product.model';
import {
  AdBudgetType,
  AdBudgetTypeOptions,
  AdCampaignDetail,
  AdCampaignSave,
  AdCtaOptions,
  AdGender,
  AdInterestTarget,
  AdLocationTarget,
  AdMetaConfig,
  AdObjective,
  AdObjectiveOptions,
  AdPlanningOption,
  AdPlatform,
  AdPlatformOptions,
  HOUSING_AGE_MAX,
  HOUSING_AGE_MIN,
  HOUSING_MIN_RADIUS_KM,
  MetaLeadForm,
  MetaTargetingOption
} from '@/media/models/campaign.model';
import { AdCampaignService } from '@/media/services/ad-campaign.service';
import { apiErrorMessage } from '@/media/services/media.service';

const API_BASE = environment.apiBaseUrl;
const MEDIA_URL = environment.mediaUrl;

/**
 * SEO campaign planner: property (a shoot request with a PI code), budget & schedule (start no earlier than the
 * editors' estimate), audience (Housing ad rules: ages 18–65+, all genders, ≥15 km radius) and creative.
 * config.data: { campaignId? } to edit, { requestId? } to preselect a property.
 */
@Component({
  selector: 'app-campaign-form',
  imports: [
    CommonModule, FormsModule, AutoComplete, ButtonModule, DatePickerModule, DividerModule, InputNumberModule, InputTextModule,
    MessageModule, Select, SelectButton, TagModule, TextareaModule
  ],
  templateUrl: './campaign-form.html'
})
export class CampaignForm implements OnDestroy {
  private campaignService = inject(AdCampaignService);
  private messageService = inject(MessageService);
  ref = inject(DynamicDialogRef);
  config = inject(DynamicDialogConfig);

  readonly campaignId: number | undefined = this.config.data?.campaignId;
  readonly minRadius = HOUSING_MIN_RADIUS_KM;
  readonly ageMin = HOUSING_AGE_MIN;
  readonly ageMax = HOUSING_AGE_MAX;

  platformOptions = AdPlatformOptions;
  objectiveOptions = AdObjectiveOptions;
  budgetTypeOptions = AdBudgetTypeOptions;
  ctaOptions = AdCtaOptions;
  budgetTypeEnum = AdBudgetType;
  objectiveEnum = AdObjective;

  // ── Form state
  requestId = signal<number | null>(this.config.data?.requestId ?? null);
  name = '';
  platform = AdPlatform.Both;
  objective = AdObjective.Leads;
  budgetType = AdBudgetType.Daily;
  budgetAmount: number | null = null;
  start: Date | null = null;
  end: Date | null = null;
  locations: AdLocationTarget[] = [{ name: 'Dhaka', type: 'city', radiusKm: 25 }];
  newLocation = '';
  interests: AdInterestTarget[] = [];
  newInterest = '';
  audienceNote = '';
  primaryText = '';
  headline = '';
  description = '';
  cta: string | null = 'LEARN_MORE';
  imageIds = signal<number[]>([]);
  videoLink = '';
  leadFormId: string | null = '';

  saving = false;
  submitted = false;
  loaded: AdCampaignDetail | undefined;

  // ── Data
  private search = signal('');
  private searchTimer?: ReturnType<typeof setTimeout>;

  options = httpResource<ApiResponse<AdPlanningOption[]>>(() =>
    this.campaignId ? undefined : this.campaignService.planningOptionsUrl(this.search())
  );

  private existing = httpResource<ApiResponse<AdCampaignDetail>>(() =>
    this.campaignId ? this.campaignService.detailUrl(this.campaignId) : undefined
  );

  // ── Meta lookups (only when the server has a Meta token; otherwise the free-text inputs stay)
  private metaConfig = httpResource<ApiResponse<AdMetaConfig>>(() => this.campaignService.metaConfigUrl());
  metaLookups = computed(() => !!this.metaConfig.value()?.data?.insights);

  leadForms = httpResource<ApiResponse<MetaLeadForm[]>>(() =>
    this.metaLookups() ? this.campaignService.leadFormsUrl() : undefined
  );
  leadFormOptions = computed(() => (this.leadForms.value()?.data ?? [])
    .map(f => ({ label: f.status && f.status !== 'ACTIVE' ? `${f.name} (${f.status.toLowerCase()})` : f.name, value: f.id })));

  locationQuery: MetaTargetingOption | string | null = null;
  interestQuery: MetaTargetingOption | string | null = null;
  locationSuggestions: MetaTargetingOption[] = [];
  interestSuggestions: MetaTargetingOption[] = [];

  selectedOption = computed(() => this.options.value()?.data?.find(o => o.requestId === this.requestId()));

  /** Latest editor estimate — the planner won't start a campaign before it. */
  readyAt = computed(() => this.loaded?.editingReadyAt ?? this.selectedOption()?.editingReadyAt ?? null);
  minStart = computed(() => {
    const ready = this.readyAt();
    return ready && ready > Date.now() ? new Date(ready) : new Date();
  });

  private productId = computed(() => this.loaded?.productId ?? this.selectedOption()?.productId ?? null);

  media = httpResource<ApiResponse<ProductDetailsResponse>>(() => {
    const id = this.productId();
    return id ? `${API_BASE}/product/details?propertyId=${id}` : undefined;
  });

  images = computed(() => (this.media.value()?.data?.mediaFiles ?? [])
    .filter(m => (m.mediaType === FileType.Image || m.mediaType === FileType.Thumbnail) && m.url && m.url !== 'undefined'));
  videos = computed(() => (this.media.value()?.data?.mediaFiles ?? [])
    .filter(m => m.mediaType === FileType.Video && m.url && m.url !== 'undefined'));

  constructor() {
    effect(() => {
      const c = this.existing.value()?.data;
      if (!c || this.loaded) return;
      this.loaded = c;
      this.requestId.set(c.requestId ?? null);
      this.name = c.name;
      this.platform = c.platform;
      this.objective = c.objective;
      this.budgetType = c.budgetType;
      this.budgetAmount = c.budgetAmount;
      this.start = c.plannedStartAt ? new Date(c.plannedStartAt) : null;
      this.end = c.plannedEndAt ? new Date(c.plannedEndAt) : null;
      this.locations = c.locations.length ? c.locations : this.locations;
      this.interests = c.interests;
      this.audienceNote = c.audienceNote ?? '';
      this.primaryText = c.primaryText ?? '';
      this.headline = c.headline ?? '';
      this.description = c.description ?? '';
      this.cta = c.cta ?? null;
      this.imageIds.set(c.imageIds);
      this.videoLink = c.videoLink ?? '';
      this.leadFormId = c.leadFormId ?? '';
    });

    // Suggest a name and the earliest start once a property is picked.
    effect(() => {
      const o = this.selectedOption();
      if (!o || this.campaignId) return;
      if (!this.name) this.name = `${o.piCode ?? 'Property'} — ${new Date().toLocaleString('en', { month: 'short', year: 'numeric' })}`;
      if (!this.start) this.start = this.minStart();
    });
  }

  mediaUrl(file: string): string {
    return /^https?:/i.test(file) ? file : `${MEDIA_URL}/${file}`;
  }

  onFilter(event: SelectFilterEvent) {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.search.set(event.filter ?? ''), 350);
  }

  toggleImage(id: number) {
    this.imageIds.update(ids => ids.includes(id) ? ids.filter(i => i !== id) : [...ids, id]);
  }

  addLocation() {
    const name = this.newLocation.trim();
    if (!name) return;
    this.locations = [...this.locations, { name, type: 'city', radiusKm: Math.max(this.minRadius, 15) }];
    this.newLocation = '';
  }

  searchLocations(event: AutoCompleteCompleteEvent) {
    this.campaignService.searchTargeting('location', event.query).subscribe({
      next: res => this.locationSuggestions = res.data ?? [],
      error: () => this.locationSuggestions = []
    });
  }

  /** Locations picked from Meta carry the key the ad set needs; a free-text one has to be picked again before API publishing. */
  pickLocation(event: AutoCompleteSelectEvent) {
    const o = event.value as MetaTargetingOption;
    this.locationQuery = null;
    if (!o.key || this.locations.some(l => l.key === o.key)) return;
    const type: AdLocationTarget['type'] = o.type === 'region' ? 'region' : o.type === 'country' ? 'country' : 'city';
    this.locations = [...this.locations, { key: o.key, name: o.description ? `${o.name}, ${o.description}` : o.name, type, radiusKm: Math.max(this.minRadius, 15) }];
  }

  searchInterests(event: AutoCompleteCompleteEvent) {
    this.campaignService.searchTargeting('interest', event.query).subscribe({
      next: res => this.interestSuggestions = res.data ?? [],
      error: () => this.interestSuggestions = []
    });
  }

  pickInterest(event: AutoCompleteSelectEvent) {
    const o = event.value as MetaTargetingOption;
    this.interestQuery = null;
    if (!o.id || this.interests.some(x => x.id === o.id)) return;
    this.interests = [...this.interests, { id: o.id, name: o.name }];
  }

  removeLocation(i: number) {
    this.locations = this.locations.filter((_, idx) => idx !== i);
  }

  addInterest() {
    const name = this.newInterest.trim();
    if (!name || this.interests.some(x => x.name.toLowerCase() === name.toLowerCase())) return;
    this.interests = [...this.interests, { name }];
    this.newInterest = '';
  }

  removeInterest(i: number) {
    this.interests = this.interests.filter((_, idx) => idx !== i);
  }

  /** First problem with the plan, or null. Mirrors the API checks so SEO sees them before saving. */
  get problem(): string | null {
    if (!this.requestId()) return 'Pick the property.';
    if (!this.name.trim()) return 'Give the campaign a name.';
    if (!this.budgetAmount || this.budgetAmount <= 0) return 'Set a budget.';
    if (this.budgetType === AdBudgetType.Lifetime && !this.end) return 'A lifetime budget needs an end date.';
    if (this.start && this.end && this.end <= this.start) return 'The end must be after the start.';
    const ready = this.readyAt();
    if (this.start && ready && this.start.getTime() < ready) return 'The campaign can’t start before editing is estimated to finish.';
    if (this.locations.some(l => !l.radiusKm || l.radiusKm < this.minRadius)) return `Each location needs a radius of at least ${this.minRadius} km.`;
    return null;
  }

  save() {
    this.submitted = true;
    if (this.problem) return;

    const body: AdCampaignSave = {
      requestId: this.requestId()!,
      name: this.name.trim(),
      platform: this.platform,
      objective: this.objective,
      budgetType: this.budgetType,
      budgetAmount: this.budgetAmount!,
      plannedStartAt: this.start?.getTime() ?? null,
      plannedEndAt: this.end?.getTime() ?? null,
      locations: this.locations,
      ageMin: this.ageMin,
      ageMax: this.ageMax,
      gender: AdGender.All,
      interests: this.interests,
      audienceNote: this.audienceNote.trim() || null,
      primaryText: this.primaryText.trim() || null,
      headline: this.headline.trim() || null,
      description: this.description.trim() || null,
      cta: this.cta,
      imageIds: this.imageIds(),
      videoLink: this.videoLink.trim() || null,
      leadFormId: this.leadFormId?.trim() || null
    };

    this.saving = true;
    const call = this.campaignId ? this.campaignService.update(this.campaignId, body) : this.campaignService.create(body);
    call.subscribe({
      next: (res) => {
        this.saving = false;
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: this.campaignId ? 'Campaign plan updated.' : 'Campaign planned.' });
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
