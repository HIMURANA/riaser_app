import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DynamicDialogConfig } from 'primeng/dynamicdialog';
import { Skeleton } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';

import { MouShortNamePipe } from '@/shared/pipes/mou-short-name.pipe';
import { ProductService } from '@/product/services/product.service';
import { ProductBasicInfo, PurposeEnum } from '@/product/models/product.model';
import { propertyTypeLabel } from '@/media/models/media.model';

interface Fact { label: string; value: string; }

/**
 * Read-only basic info of the property behind a media request: what it is, where, how big, the price and the building.
 * Same facts as the Basic Info tab of the property overview, without the follow-up tools.
 */
@Component({
  selector: 'app-media-property-info',
  imports: [CommonModule, Skeleton, TagModule],
  providers: [MouShortNamePipe],
  template: `
    @if (loading()) {
    <div class="flex flex-col gap-3"><p-skeleton height="5rem" /><p-skeleton height="7rem" /><p-skeleton height="7rem" /></div>
    } @else if (error()) {
    <div class="flex items-center gap-2 p-3 rounded-lg bg-red-50 dark:bg-red-950/30 text-red-600"><i class="pi pi-exclamation-circle"></i>{{ error() }}</div>
    } @else if (p(); as p) {
    <div class="flex flex-col gap-3">
      <div class="rounded-lg bg-surface-50 dark:bg-surface-800 p-4">
        <div class="flex flex-wrap items-start justify-between gap-2">
          <div class="min-w-0">
            <div class="text-lg font-semibold leading-tight">{{ typeName() }}</div>
            <div class="mt-1 text-sm text-muted-color"><i class="pi pi-map-marker !text-xs mr-1"></i>{{ place() }}</div>
          </div>
          <p-tag [value]="purposeLabel()" [severity]="purposeSeverity()" />
        </div>
        @if (highlights().length) {
        <div class="mt-3 grid gap-2" [style.grid-template-columns]="'repeat(' + highlights().length + ', minmax(0, 1fr))'">
          @for (h of highlights(); track h.label) {
          <div class="rounded-md bg-surface-0 dark:bg-surface-900 px-3 py-2 min-w-0">
            <div class="text-xs text-muted-color">{{ h.label }}</div>
            <div class="font-semibold text-sm sm:text-base break-words">{{ h.value }}</div>
          </div>
          }
        </div>
        }
      </div>

      @if (propertyFacts().length) {
      <section class="rounded-lg border border-surface-200 dark:border-surface-700 p-3">
        <h3 class="m-0 mb-3 flex items-center gap-2 text-xs font-semibold uppercase tracking-wide text-muted-color"><i class="pi pi-home !text-sm"></i>Property</h3>
        <dl class="m-0 grid grid-cols-2 sm:grid-cols-3 gap-x-4 gap-y-3 text-sm">
          @for (f of propertyFacts(); track f.label) {
          <div class="min-w-0"><dt class="text-xs text-muted-color">{{ f.label }}</dt><dd class="m-0 font-medium break-words">{{ f.value }}</dd></div>
          }
        </dl>
      </section>
      }

      @if (priceFacts().length) {
      <section class="rounded-lg border border-surface-200 dark:border-surface-700 p-3">
        <h3 class="m-0 mb-3 flex items-center gap-2 text-xs font-semibold uppercase tracking-wide text-muted-color"><i class="pi pi-wallet !text-sm"></i>Price</h3>
        <dl class="m-0 grid grid-cols-2 sm:grid-cols-3 gap-x-4 gap-y-3 text-sm">
          @for (f of priceFacts(); track f.label) {
          <div class="min-w-0"><dt class="text-xs text-muted-color">{{ f.label }}</dt><dd class="m-0 font-medium break-words">{{ f.value }}</dd></div>
          }
        </dl>
      </section>
      }

      @if (buildingFacts().length) {
      <section class="rounded-lg border border-surface-200 dark:border-surface-700 p-3">
        <h3 class="m-0 mb-3 flex items-center gap-2 text-xs font-semibold uppercase tracking-wide text-muted-color"><i class="pi pi-building !text-sm"></i>Building and rooms</h3>
        <dl class="m-0 grid grid-cols-2 sm:grid-cols-3 gap-x-4 gap-y-3 text-sm">
          @for (f of buildingFacts(); track f.label) {
          <div class="min-w-0"><dt class="text-xs text-muted-color">{{ f.label }}</dt><dd class="m-0 font-medium break-words">{{ f.value }}</dd></div>
          }
        </dl>
      </section>
      }

      @if (p.remarks) {
      <div class="rounded-lg border border-surface-200 dark:border-surface-700 p-3 text-sm whitespace-pre-line">
        <div class="mb-1 text-xs text-muted-color">Remarks</div>{{ p.remarks }}
      </div>
      }
    </div>
    }
  `
})
export class PropertyInfo {
  private productService = inject(ProductService);
  private config = inject(DynamicDialogConfig<{ productId: number }>);
  private mou = inject(MouShortNamePipe);

  loading = signal(true);
  error = signal('');
  p = signal<ProductBasicInfo | null>(null);

  constructor() {
    const id = this.config.data?.productId as number | undefined;
    if (!id) {
      this.loading.set(false);
      this.error.set('No property selected.');
      return;
    }
    this.productService.getBasicInfoFull(id).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (res?.success && res.data) this.p.set(res.data as ProductBasicInfo);
        else this.error.set('Property not found.');
      },
      error: () => {
        this.loading.set(false);
        this.error.set('Could not load the property.');
      }
    });
  }

  private isLand = () => String(this.p()?.purpose) === PurposeEnum.Land;

  typeName = () => propertyTypeLabel(this.p()?.propertyTypeName);
  place = () => [this.p()?.cityName, this.p()?.areaName, this.p()?.zoneName].filter(Boolean).join(', ');

  purposeLabel = () => ({ [PurposeEnum.Sell]: 'For sale', [PurposeEnum.Rent]: 'For rent', [PurposeEnum.Land]: 'Land' }[String(this.p()?.purpose)] ?? '');
  purposeSeverity = () => ({ [PurposeEnum.Sell]: 'success', [PurposeEnum.Rent]: 'info', [PurposeEnum.Land]: 'warn' }[String(this.p()?.purpose)] as 'success' | 'info' | 'warn' | undefined);

  /** Number with its unit, empty when there is no number. */
  private withUnit(value: string | null | undefined, unitId: number | null | undefined, unitName?: string | null): string {
    if (!value) return '';
    return `${value} ${unitName || this.mou.transform(unitId)}`.trim();
  }

  private only(facts: Fact[]): Fact[] {
    return facts.filter((f) => f.value);
  }

  private money(v?: string | null): string {
    return v ? `৳ ${Number(v).toLocaleString('en-BD')}` : '';
  }

  /** The facts a viewer wants first, shown as tiles under the title. */
  highlights = (): Fact[] => {
    const p = this.p();
    if (!p) return [];
    return this.only([
      { label: this.isLand() ? 'Plot size' : 'Size', value: this.withUnit(p.size, p.measurementUnitId, p.measurementUnitName) },
      { label: 'Asking price', value: this.money(p.askingPrice) },
      ...(this.isLand() ? [] : [{ label: 'Bedrooms', value: p.bedRoom ?? '' }, { label: 'Bathrooms', value: p.bathRoom ?? '' }])
    ]);
  };

  propertyFacts = (): Fact[] => {
    const p = this.p();
    if (!p) return [];
    return this.only([
      { label: 'Land size', value: this.withUnit(p.landSize, p.landMouUnitId) },
      { label: 'Facing', value: p.facing ?? '' },
      { label: 'Road size', value: p.roadSize ? `${p.roadSize} ft` : '' },
      { label: 'Block / sector', value: p.zoneName ?? '' },
      { label: 'Road', value: p.road ?? '' },
      { label: this.isLand() ? 'Plot' : 'House', value: p.houseNo ?? '' },
      { label: 'Seller', value: p.sellerName ?? '' }
    ]);
  };

  priceFacts = (): Fact[] => {
    const p = this.p();
    if (!p) return [];
    return this.only([{ label: 'Service charge', value: this.money(p.serviceCharge) }]);
  };

  buildingFacts = (): Fact[] => {
    const p = this.p();
    if (!p || this.isLand()) return [];
    const yn = (v?: boolean | null) => (v == null ? '' : v ? 'Yes' : 'No');
    return this.only([
      { label: 'Balcony', value: p.balcony ?? '' },
      { label: 'Parking', value: p.parking ?? '' },
      { label: 'Elevators', value: p.noOfElevator ?? '' },
      { label: 'Storied', value: p.buildingStoried ?? '' },
      { label: 'Unit per floor', value: p.unitPerFloor ?? '' },
      { label: 'Available floor', value: p.availableFloor ?? '' },
      { label: 'Available unit', value: p.availableUnit ?? '' },
      { label: 'Developer', value: p.developerName ?? '' },
      { label: 'Handover', value: Number.isNaN(new Date(p.handoverYear ?? '').getTime()) ? '' : new Date(p.handoverYear!).getFullYear().toString() },
      { label: 'Servant room', value: yn(p.servantRoom) },
      { label: 'Titas gas', value: yn(p.titasGas) },
      { label: 'Electricity backup', value: yn(p.electricityBackup) }
    ]);
  };
}
