import { Component, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ChartModule } from 'primeng/chart';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { MessageModule } from 'primeng/message';
import { Skeleton } from 'primeng/skeleton';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { FormsModule } from '@angular/forms';
import { SelectButton } from 'primeng/selectbutton';

import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { optionOf } from '@/media/models/media.model';
import { AdBudgetType, AdCampaignDetail, AdCampaignStatusOptions, AdPerformance, AdPlatformOptions, fromYmd } from '@/media/models/campaign.model';
import { AdCampaignService } from '@/media/services/ad-campaign.service';
import { apiErrorMessage } from '@/media/services/media.service';

/** One campaign: its plan, daily spend/leads from Meta, and the CRM leads it produced. config.data.id */
@Component({
  selector: 'app-campaign-performance',
  imports: [CommonModule, FormsModule, ButtonModule, ChartModule, MessageModule, SelectButton, Skeleton, TableModule, TagModule, TooltipModule],
  templateUrl: './campaign-performance.html'
})
export class CampaignPerformance {
  private campaignService = inject(AdCampaignService);
  private messageService = inject(MessageService);
  private menuStore = inject(MenuStore);
  ref = inject(DynamicDialogRef);
  config = inject(DynamicDialogConfig);

  private id: number = this.config.data.id;
  budgetTypeEnum = AdBudgetType;
  canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdCampaign, PermissionEnum.Write));

  campaign = httpResource<ApiResponse<AdCampaignDetail>>(() => this.campaignService.detailUrl(this.id));
  performance = httpResource<ApiResponse<AdPerformance>>(() => this.campaignService.performanceUrl(this.id));

  c = computed(() => this.campaign.value()?.data);
  p = computed(() => this.performance.value()?.data);
  status = computed(() => optionOf(AdCampaignStatusOptions, this.c()?.status));
  platform = computed(() => optionOf(AdPlatformOptions, this.c()?.platform));

  syncing = signal(false);
  tab = signal<'queries' | 'leads'>('queries');

  currency = computed(() => this.p()?.currency || this.c()?.currency || 'USD');

  /** Rough BDT figure for a USD amount, when a rate is configured on the server. */
  bdt(amount: number | null | undefined): number | null {
    const rate = this.p()?.usdToBdt;
    return rate && amount != null ? amount * rate : null;
  }

  chartData = computed(() => {
    const days = this.p()?.days ?? [];
    const style = getComputedStyle(document.documentElement);
    const primary = style.getPropertyValue('--p-primary-500') || '#10b981';
    const accent = style.getPropertyValue('--p-orange-400') || '#fb923c';
    return {
      labels: days.map(d => fromYmd(d.date).toLocaleDateString('en', { day: '2-digit', month: 'short' })),
      datasets: [
        { type: 'bar', label: 'Spend (USD)', data: days.map(d => d.spend), backgroundColor: primary, yAxisID: 'y', borderRadius: 4 },
        { type: 'line', label: 'Form submissions', data: days.map(d => d.leads), borderColor: accent, backgroundColor: accent, yAxisID: 'y1', tension: 0.3 }
      ]
    };
  });

  chartOptions = computed(() => {
    const style = getComputedStyle(document.documentElement);
    const text = style.getPropertyValue('--text-color') || '#334155';
    const muted = style.getPropertyValue('--text-color-secondary') || '#64748b';
    const grid = style.getPropertyValue('--surface-border') || '#e2e8f0';
    return {
      maintainAspectRatio: false,
      plugins: { legend: { labels: { color: text } } },
      scales: {
        x: { ticks: { color: muted }, grid: { display: false } },
        y: { position: 'left', ticks: { color: muted }, grid: { color: grid }, title: { display: true, text: 'Spend', color: muted } },
        y1: { position: 'right', ticks: { color: muted, precision: 0 }, grid: { display: false }, title: { display: true, text: 'Form submissions', color: muted } }
      }
    };
  });

  sync() {
    this.syncing.set(true);
    this.campaignService.sync(this.id).subscribe({
      next: () => {
        this.syncing.set(false);
        this.campaign.reload();
        this.performance.reload();
        this.messageService.add({ severity: 'success', summary: 'Synced', detail: 'Latest numbers pulled from Meta.' });
      },
      error: (err) => {
        this.syncing.set(false);
        this.messageService.add({ severity: 'error', summary: 'Sync failed', detail: apiErrorMessage(err) });
      }
    });
  }

  close() {
    this.ref.close();
  }
}
