import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { MultiSelect } from 'primeng/multiselect';
import { Select } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { Skeleton } from 'primeng/skeleton';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { AdCampaignStatus, optionOf } from '@/media/models/media.model';
import {
  AdBudgetType, AdCampaignListItem, AdCampaignStatusOptions, AdMetaConfig, AdObjectiveOptions, AdPlatformOptions, AdPropertyOption
} from '@/media/models/campaign.model';
import { AdCampaignService } from '@/media/services/ad-campaign.service';
import { AdQueryService } from '@/lead-management/services/ad-query.service';
import { MasterDataStore } from '@/store/master/master-data.store';
import { switchMap } from 'rxjs';
import { AdQueryUserRef } from '@/lead-management/models/ad-query.model';
import { apiErrorMessage } from '@/media/services/media.service';
import { CampaignForm } from '../campaign-form/campaign-form';
import { CampaignPerformance } from '../campaign-performance/campaign-performance';

type View = 'live' | 'attention' | 'paused' | 'planned' | 'ended' | 'unlinked';

const VIEW_STATUSES: Record<View, AdCampaignStatus[]> = {
  live: [],
  attention: [],
  paused: [],
  planned: [AdCampaignStatus.Draft, AdCampaignStatus.Planned, AdCampaignStatus.ReadyToPublish, AdCampaignStatus.Failed],
  ended: [AdCampaignStatus.Completed, AdCampaignStatus.Cancelled],
  unlinked: []
};

/** How Meta's effective ad status reads to SEO: a plain label, a colour and what to do about it. */
const DELIVERY: Record<string, { label: string; severity: 'success' | 'warn' | 'danger' | 'info' | 'secondary'; icon: string; hint: string }> = {
  ACTIVE: { label: 'Live', severity: 'success', icon: 'pi pi-check-circle', hint: 'Delivering now.' },
  PAUSED: { label: 'Paused', severity: 'warn', icon: 'pi pi-pause', hint: 'This ad is switched off in Ads Manager.' },
  CAMPAIGN_PAUSED: { label: 'Campaign paused', severity: 'warn', icon: 'pi pi-pause', hint: 'The campaign it belongs to is paused.' },
  ADSET_PAUSED: { label: 'Ad set paused', severity: 'warn', icon: 'pi pi-pause', hint: 'The ad set it belongs to is paused.' },
  DISAPPROVED: { label: 'Rejected by Meta', severity: 'danger', icon: 'pi pi-ban', hint: 'Meta rejected this ad. Fix it in Ads Manager and request a review.' },
  WITH_ISSUES: { label: 'Has issues', severity: 'danger', icon: 'pi pi-exclamation-triangle', hint: 'Meta found a problem (payment, targeting or creative). Open Ads Manager to see it.' },
  PENDING_REVIEW: { label: 'In review', severity: 'info', icon: 'pi pi-clock', hint: 'Meta is reviewing this ad.' },
  IN_PROCESS: { label: 'In review', severity: 'info', icon: 'pi pi-clock', hint: 'Meta is processing this ad.' },
  PENDING_BILLING_INFO: { label: 'Billing needed', severity: 'danger', icon: 'pi pi-credit-card', hint: 'Add or fix the payment method in Ads Manager.' },
  ARCHIVED: { label: 'Archived', severity: 'secondary', icon: 'pi pi-inbox', hint: 'Archived in Ads Manager.' },
  DELETED: { label: 'Deleted', severity: 'secondary', icon: 'pi pi-trash', hint: 'Deleted in Ads Manager.' }
};

/**
 * SEO panel (ad_campaign). Ads are created in Meta Ads Manager; this screen imports them, shows delivery status and
 * results (cost, clicks, CTA, leads) in the ad account's currency, and lets SEO link an ad to a plan or a property.
 */
@Component({
  selector: 'app-campaign-list',
  imports: [
    CommonModule, FormsModule, ButtonModule, ConfirmDialog, DialogModule, DynamicDialogModule, IconFieldModule, InputIconModule,
    InputTextModule, MessageModule, MultiSelect, Select, SelectButtonModule, Skeleton, TableModule, TagModule, TooltipModule
  ],
  providers: [DialogService, ConfirmationService],
  templateUrl: './campaign-list.html'
})
export class CampaignList implements OnInit, OnDestroy {
  private campaignService = inject(AdCampaignService);
  private queryService = inject(AdQueryService);
  private messageService = inject(MessageService);
  private dialogService = inject(DialogService);
  private confirmationService = inject(ConfirmationService);
  private route = inject(ActivatedRoute);
  menuStore = inject(MenuStore);
  private masterDataStore = inject(MasterDataStore);

  statusEnum = AdCampaignStatus;
  budgetTypeEnum = AdBudgetType;

  metaConfig = httpResource<ApiResponse<AdMetaConfig>>(() => this.campaignService.metaConfigUrl());
  metaReady = computed(() => !!this.metaConfig.value()?.data?.insights);
  usdToBdt = computed(() => this.metaConfig.value()?.data?.usdToBdt ?? null);
  canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdCampaign, PermissionEnum.Write));
  canChoosePerson = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdQueryAssign, PermissionEnum.Write));

  counts = httpResource<ApiResponse<Record<View, number>>>(() => this.campaignService.countsUrl());
  tabs: { value: View; label: string; icon: string; cls: string }[] = [
    { value: 'live', label: 'Live now', icon: 'pi pi-megaphone', cls: 'text-green-600' },
    { value: 'attention', label: 'Needs attention', icon: 'pi pi-exclamation-triangle', cls: 'text-red-500' },
    { value: 'paused', label: 'Paused', icon: 'pi pi-pause', cls: 'text-orange-500' },
    { value: 'unlinked', label: 'Not on a property', icon: 'pi pi-home', cls: '' },
    { value: 'planned', label: 'Planned', icon: 'pi pi-calendar', cls: '' },
    { value: 'ended', label: 'Ended', icon: 'pi pi-flag', cls: 'text-muted-color' }
  ];
  view = signal<View>('live');
  emptyText: Record<View, string> = {
    live: 'No ad is delivering right now. Press “Sync from Meta” to refresh.',
    attention: 'Nothing needs attention. Rejected ads, ads with issues and ads in review would appear here.',
    paused: 'No paused ads.',
    unlinked: 'Every live ad is attached to a property.',
    planned: 'No plans yet. Use “Plan campaign” to prepare one.',
    ended: 'No ended campaigns.'
  };

  delivery = (c: AdCampaignListItem) => c.metaEffectiveStatus ? (DELIVERY[c.metaEffectiveStatus] ?? { label: c.metaEffectiveStatus, severity: 'secondary' as const, icon: 'pi pi-info-circle', hint: 'Status reported by Meta.' }) : null;
  search = signal('');
  private searchTimer?: ReturnType<typeof setTimeout>;

  campaigns = httpResource<ApiResponse<AdCampaignListItem[]>>(() =>
    this.campaignService.listUrl(
      VIEW_STATUSES[this.view()], this.search(), this.view() === 'unlinked',
      this.view() === 'live' || this.view() === 'unlinked' ? 'live' : this.view() === 'attention' ? 'attention' : this.view() === 'paused' ? 'paused' : undefined)
  );

  busy = false;

  // Link dialogs
  linkPlan: AdCampaignListItem | null = null;      // plan -> pick an imported ad
  attachAd: AdCampaignListItem | null = null;      // imported ad -> pick a property
  pickId: number | null = null;
  pickSubmitted = false;

  private unlinkedAds = httpResource<ApiResponse<AdCampaignListItem[]>>(() =>
    this.linkOpen() ? this.campaignService.listUrl([], '', true, 'live') : undefined);
  /** Server-side search over every property: the list is far too long to load whole. */
  /** null = the attach dialog is closed (plain fields don't re-run a resource, so a signal says when it opens). */
  propertySearch = signal<string | null>(null);
  private linkOpen = signal(false);
  private propertyTimer?: ReturnType<typeof setTimeout>;
  private properties = httpResource<ApiResponse<AdPropertyOption[]>>(() =>
    this.propertySearch() !== null ? this.campaignService.propertiesUrl(this.propertySearch()!) : undefined);

  onPropertyFilter(text: string) {
    clearTimeout(this.propertyTimer);
    this.propertyTimer = setTimeout(() => this.propertySearch.set(text ?? ''), 300);
  }

  // Who follows up this ad's form queries
  // Backed by a signal so the people list loads when the dialog opens (a plain field would not re-run the resource).
  private followTargetSig = signal<AdCampaignListItem | null>(null);
  get followTarget() { return this.followTargetSig(); }
  set followTarget(v: AdCampaignListItem | null) { this.followTargetSig.set(v); }
  /** Chosen follow-up people; empty = anyone who works queries. */
  followPersonIds: number[] = [];
  private followPeople = httpResource<ApiResponse<AdQueryUserRef[]>>(() => this.followTarget ? this.queryService.assigneesUrl() : undefined);
  followOptions = computed(() => this.followPeople.value()?.data ?? []);

  // What a lead made from this ad's queries is. SEO sets it here; nothing is guessed from the form.
  leadPurposeOptions = [
    { label: 'Not set', value: 0 },
    { label: 'For sale', value: 1 },
    { label: 'For rent', value: 2 },
    { label: 'Land', value: 3 }
  ];
  leadGoal = 1;
  goalOptions = [
    { label: 'Buyers (want to buy / rent)', value: 1 },
    { label: 'Owners (want to sell / let)', value: 2 }
  ];
  leadPurpose = 0;
  leadTypeId: number | null = null;
  leadAreaId: number | null = null;

  /** Property types that fit the chosen purpose (land types for land, the rest otherwise). */
  leadTypeOptions(): { id: number; name: string }[] {
    const land = this.leadPurpose === 3;
    return this.masterDataStore.items().propertyTypes
      .filter((p) => !!p.isLand === land)
      .map((p) => ({ id: p.id, name: `${p.name} · ${p.propertyCategory === 2 ? 'Commercial' : 'Residential'}` }));
  }
  leadAreaOptions = computed(() => this.masterDataStore.items().areas.map((a) => ({ id: a.id, name: a.name })));

  onLeadPurposeChange() {
    // A type picked for another purpose no longer fits.
    if (!this.leadTypeOptions().some((o) => o.id === this.leadTypeId)) this.leadTypeId = null;
  }

  openFollowUp(c: AdCampaignListItem) {
    this.followTarget = c;
    // Older rows only have the single id.
    this.followPersonIds = c.queryAssigneeIds?.length ? [...c.queryAssigneeIds] : c.queryAssigneeId ? [c.queryAssigneeId] : [];
    this.leadGoal = c.leadGoal ?? 1;
    this.leadPurpose = c.queryPurpose ?? 0;
    this.leadTypeId = c.queryPropertyTypeId ?? null;
    this.leadAreaId = c.queryAreaId ?? null;
  }

  saveFollowUp() {
    const target = this.followTarget;
    if (!target) return;
    if (this.leadPurpose > 0 && (!this.leadTypeId || !this.leadAreaId)) {
      this.messageService.add({ severity: 'warn', summary: 'Almost', detail: 'Pick the property type and the area too.' });
      return;
    }
    this.busy = true;
    this.queryService.setCampaignLeadGoal(target.id, this.leadGoal).pipe(
      switchMap(() => this.queryService.setCampaignFollowUpPeople(target.id, this.followPersonIds)),
      switchMap(() => this.queryService.setCampaignLeadType(target.id, this.leadPurpose, this.leadPurpose > 0 ? this.leadTypeId! : 0, this.leadPurpose > 0 ? this.leadAreaId! : 0))
    ).subscribe({
      next: () => {
        this.busy = false;
        this.followTarget = null;
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: this.leadGoal === 2 ? 'New forms of this ad go to Owner Follow-up.' : 'New form queries of this ad use these settings.' });
        this.campaigns.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }

  adOptions = computed(() => (this.unlinkedAds.value()?.data ?? []).map(a => ({ id: a.id, label: `${a.name} · ad ${a.metaAdId}` })));
  propertyOptions = computed(() => (this.properties.value()?.data ?? []).map(o => ({ id: o.productId, label: o.label })));

  constructor() {
    this.menuStore.load();
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.queryParamMap.get('id'));
    if (id) this.openPerformance(id);
  }

  status = (c: AdCampaignListItem) => optionOf(AdCampaignStatusOptions, c.status);
  platform = (c: AdCampaignListItem) => optionOf(AdPlatformOptions, c.platform);
  objective = (c: AdCampaignListItem) => optionOf(AdObjectiveOptions, c.objective);

  /** "$12.50" in the account currency. */
  currencyOf = (c: AdCampaignListItem) => c.currency || 'USD';

  /** Rough BDT figure for an amount in USD, when a rate is configured. */
  bdt(amount: number): number | null {
    const rate = this.usdToBdt();
    return rate ? amount * rate : null;
  }

  onSearch(value: string) {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.search.set(value), 350);
  }

  newCampaign() {
    this.openForm({});
  }

  edit(c: AdCampaignListItem) {
    this.openForm({ campaignId: c.id });
  }

  private openForm(data: { campaignId?: number; requestId?: number }) {
    this.dialogService.open(CampaignForm, {
      header: data.campaignId ? 'Edit campaign plan' : 'Plan an ad campaign',
      data,
      modal: true,
      closable: true,
      style: { width: '60rem', 'max-width': '96vw' },
      contentStyle: { 'max-height': '80vh', overflow: 'auto' }
    })?.onClose.subscribe(res => res && this.campaigns.reload());
  }

  openPerformance(id: number) {
    this.dialogService.open(CampaignPerformance, {
      header: 'Campaign performance',
      data: { id },
      modal: true,
      closable: true,
      dismissableMask: true,
      style: { width: '64rem', 'max-width': '96vw' },
      contentStyle: { 'max-height': '82vh', overflow: 'auto' }
    })?.onClose.subscribe(() => this.campaigns.reload());
  }

  syncAll() {
    this.busy = true;
    this.campaignService.importAll().subscribe({
      next: (res) => {
        this.busy = false;
        this.messageService.add({ severity: 'success', summary: 'Synced', detail: `${res.data?.synced ?? 0} ad(s) updated from Meta.` });
        this.campaigns.reload();
        this.counts.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Meta sync failed', detail: apiErrorMessage(err), life: 8000 });
      }
    });
  }

  askCancel(c: AdCampaignListItem) {
    this.confirmationService.confirm({
      header: 'Cancel plan',
      icon: 'pi pi-times',
      message: `Cancel the plan “${c.name}”?`,
      acceptLabel: 'Cancel plan',
      rejectLabel: 'Keep',
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () => this.run(this.campaignService.cancel(c.id), 'Plan cancelled.')
    });
  }

  openLinkAd(c: AdCampaignListItem) {
    this.linkOpen.set(true);
    this.linkPlan = c;
    this.pickId = null;
    this.pickSubmitted = false;
  }

  openAttach(c: AdCampaignListItem) {
    this.propertySearch.set('');
    this.attachAd = c;
    this.pickId = null;
    this.pickSubmitted = false;
  }

  closePick() {
    this.propertySearch.set(null);
    this.linkOpen.set(false);
    this.linkPlan = null;
    this.attachAd = null;
  }

  confirmPick() {
    this.pickSubmitted = true;
    if (!this.pickId) return;
    const call = this.linkPlan
      ? this.campaignService.linkAd(this.linkPlan.id, this.pickId)
      : this.campaignService.assignProperty(this.attachAd!.id, this.pickId);
    const done = this.linkPlan ? 'Meta ad linked to the plan.' : 'Ad attached to the property.';
    this.busy = true;
    call.subscribe({
      next: () => {
        this.busy = false;
        this.closePick();
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: done });
        this.campaigns.reload();
      },
      error: (err) => {
        this.busy = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) });
      }
    });
  }

  private run(call: ReturnType<AdCampaignService['cancel']>, done: string) {
    call.subscribe({
      next: () => {
        this.messageService.add({ severity: 'success', summary: 'Updated', detail: done });
        this.campaigns.reload();
      },
      error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: apiErrorMessage(err) })
    });
  }

  ngOnDestroy(): void {
    clearTimeout(this.searchTimer);
    clearTimeout(this.propertyTimer);
  }
}
