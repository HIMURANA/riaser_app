import { Component, computed, DestroyRef, effect, inject, input, model, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import { ButtonModule } from 'primeng/button';
import { BadgeModule } from 'primeng/badge';
import { DrawerModule } from 'primeng/drawer';
import { MultiSelectModule } from 'primeng/multiselect';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectButtonModule } from 'primeng/selectbutton';
import { DatePickerModule } from 'primeng/datepicker';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { TooltipModule } from 'primeng/tooltip';

import { ConstructionStatusOptions, ProductBasicInfo, RegistrationStatusOptions } from '@/product/models/product.model';
import {
    activeFilterCount,
    COUNT_CHIPS,
    facingsOf,
    handoverYearOf,
    isLand,
    isRent,
    PARKING_CHIPS,
    priceBands,
    priceLabel,
    PriceUnit,
    PropertyFilterState,
    emptyPropertyFilter,
    sizeBands,
    sizeUnitLabel,
    withoutSizeAndPrice
} from './property-filter.model';

interface CountedOption<T> {
    label: string;
    value: T;
    count: number;
}

interface ActiveChip {
    label: string;
    clear: Partial<PropertyFilterState>;
}

type ArrayKey = 'areaIds' | 'zoneIds' | 'developerIds' | 'propertyTypeIds' | 'sizeBands' | 'priceBands' | 'beds' | 'baths' | 'parkings' | 'facings' | 'constructionStatuses' | 'registrationStatuses' | 'handoverYears';

/**
 * Filter button + active-filter chips + filter drawer for the product lists.
 * Options (areas, zones, developers…) come from the loaded rows, each with its count, so nothing empty is offered.
 * Usage: `<app-property-filter [rows]="rows()" [purpose]="purpose()" [resultCount]="filtered().length" [(state)]="filterState" />`
 */
@Component({
    selector: 'app-property-filter',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, BadgeModule, DrawerModule, MultiSelectModule, InputNumberModule, SelectButtonModule, DatePickerModule, ToggleSwitchModule, TooltipModule],
    templateUrl: './property-filter.html',
    styleUrl: './property-filter.scss'
})
export class PropertyFilter {
    rows = input<ProductBasicInfo[]>([]);
    purpose = input<string | null>(null);
    resultCount = input<number>(0);
    state = model.required<PropertyFilterState>();

    open = signal(false);
    isMobile = signal(false);

    readonly countChips = COUNT_CHIPS;
    readonly parkingChips = PARKING_CHIPS;
    readonly priceUnitOptions = [
        { label: 'Lakh', value: 'lakh' as PriceUnit },
        { label: 'Crore', value: 'crore' as PriceUnit }
    ];
    readonly hasPriceOptions = [
        { label: 'Any', value: null },
        { label: 'With price', value: 'yes' },
        { label: 'No price', value: 'no' }
    ];
    readonly occupancyOptions = [
        { label: 'Any', value: null },
        { label: 'Occupied', value: 'occupied' },
        { label: 'Vacant', value: 'vacant' }
    ];
    readonly constructionOptions = ConstructionStatusOptions.map((o) => ({ label: o.label, value: Number(o.value) }));
    readonly registrationOptions = RegistrationStatusOptions.map((o) => ({ label: o.label, value: Number(o.value) }));

    land = computed(() => isLand(this.purpose()));
    rent = computed(() => isRent(this.purpose()));
    sizeBandList = computed(() => sizeBands(this.purpose()));
    priceBandList = computed(() => priceBands(this.purpose()));
    sizeUnit = computed(() => sizeUnitLabel(this.purpose()));
    priceTitle = computed(() => priceLabel(this.purpose()));
    activeCount = computed(() => activeFilterCount(this.state()));

    areaOptions = computed(() => this.countBy(this.rows(), (p) => (p.areaId ? [{ value: p.areaId, label: p.areaName }] : [])));

    /** Zones of the chosen areas only (all zones when no area is chosen); the area name is added to tell same-named blocks apart. */
    zoneOptions = computed(() => {
        const areas = this.state().areaIds;
        const scoped = areas.length ? this.rows().filter((p) => areas.includes(p.areaId)) : this.rows();
        const showArea = areas.length !== 1;
        return this.countBy(scoped, (p) => (p.zoneId ? [{ value: p.zoneId, label: showArea && p.areaName ? `${p.zoneName} · ${p.areaName}` : p.zoneName }] : []));
    });

    developerOptions = computed(() => this.countBy(this.rows(), (p) => (p.developerId ? [{ value: p.developerId, label: p.developerName ?? `#${p.developerId}` }] : [])));
    propertyTypeOptions = computed(() => this.countBy(this.rows(), (p) => (p.propertyTypeId ? [{ value: p.propertyTypeId, label: p.propertyTypeName }] : [])));
    facingOptions = computed(() => this.countBy(this.rows(), (p) => facingsOf(p).map((f) => ({ value: f, label: f }))));
    handoverYearOptions = computed(() =>
        this.countBy(this.rows(), (p) => {
            const y = handoverYearOf(p);
            return y ? [{ value: y, label: String(y) }] : [];
        }).sort((a, b) => b.value - a.value)
    );

    /** The added-date range as the date picker wants it. */
    addedRange = computed<Date[] | null>(() => {
        const { addedFrom, addedTo } = this.state();
        if (addedFrom == null) return null;
        return addedTo != null ? [new Date(addedFrom), new Date(addedTo)] : [new Date(addedFrom)];
    });

    activeChips = computed<ActiveChip[]>(() => {
        const f = this.state();
        const chips: ActiveChip[] = [];
        const names = <T>(values: T[], options: CountedOption<T>[]) => values.map((v) => options.find((o) => o.value === v)?.label ?? String(v));
        const list = (title: string, values: string[], clear: Partial<PropertyFilterState>) => {
            if (values.length) chips.push({ label: `${title}: ${values.length > 2 ? `${values.slice(0, 2).join(', ')} +${values.length - 2}` : values.join(', ')}`, clear });
        };

        list('Area', names(f.areaIds, this.areaOptions()), { areaIds: [], zoneIds: [] });
        list('Zone', names(f.zoneIds, this.zoneOptions()), { zoneIds: [] });

        const sizeParts = this.sizeBandList().filter((b) => f.sizeBands.includes(b.key)).map((b) => b.label);
        if (f.sizeMin != null || f.sizeMax != null) sizeParts.push(this.rangeText(f.sizeMin, f.sizeMax, this.sizeUnit()));
        list('Size', sizeParts, { sizeBands: [], sizeMin: null, sizeMax: null });

        const priceParts = this.priceBandList().filter((b) => f.priceBands.includes(b.key)).map((b) => b.label);
        if (f.priceMin != null || f.priceMax != null) priceParts.push(this.rangeText(f.priceMin, f.priceMax, this.rent() ? 'BDT' : f.priceUnit === 'crore' ? 'Cr' : 'L'));
        list(this.land() ? 'Price/katha' : this.rent() ? 'Rent' : 'Price', priceParts, { priceBands: [], priceMin: null, priceMax: null });
        if (f.hasPrice) chips.push({ label: f.hasPrice === 'yes' ? 'With price' : 'No price', clear: { hasPrice: null } });

        list('Bed', f.beds, { beds: [] });
        list('Bath', f.baths, { baths: [] });
        list('Parking', f.parkings.map((p) => (p === '0' ? 'None' : p)), { parkings: [] });
        list('Developer', names(f.developerIds, this.developerOptions()), { developerIds: [] });
        list('Type', names(f.propertyTypeIds, this.propertyTypeOptions()), { propertyTypeIds: [] });
        list('Facing', f.facings, { facings: [] });
        list('Status', names(f.constructionStatuses, this.constructionOptions.map((o) => ({ ...o, count: 0 }))), { constructionStatuses: [] });
        list('Registration', names(f.registrationStatuses, this.registrationOptions.map((o) => ({ ...o, count: 0 }))), { registrationStatuses: [] });
        if (f.occupancy) chips.push({ label: f.occupancy === 'occupied' ? 'Occupied' : 'Vacant', clear: { occupancy: null } });
        list('Handover', f.handoverYears.map(String), { handoverYears: [] });
        if (f.servantRoom) chips.push({ label: 'Servant room', clear: { servantRoom: false } });
        if (f.titasGas) chips.push({ label: 'Titas gas', clear: { titasGas: false } });
        if (f.electricityBackup) chips.push({ label: 'Power backup', clear: { electricityBackup: false } });
        if (f.addedFrom != null || f.addedTo != null) {
            const d = (ms: number | null) => (ms == null ? '…' : new Date(ms).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: '2-digit' }));
            chips.push({ label: `Added: ${d(f.addedFrom)} – ${d(f.addedTo ?? f.addedFrom)}`, clear: { addedFrom: null, addedTo: null } });
        }
        return chips;
    });

    constructor() {
        // Size/price bands belong to one purpose: clear them when Sell / Rent / Land changes.
        effect(() => {
            const purpose = this.purpose();
            const f = this.state();
            if (f.forPurpose !== purpose) this.state.set(withoutSizeAndPrice(f, purpose));
        });

        const mq = window.matchMedia('(max-width: 767px)');
        this.isMobile.set(mq.matches);
        const onChange = (e: MediaQueryListEvent) => this.isMobile.set(e.matches);
        mq.addEventListener('change', onChange);
        inject(DestroyRef).onDestroy(() => mq.removeEventListener('change', onChange));
    }

    patch(part: Partial<PropertyFilterState>) {
        this.state.update((f) => ({ ...f, ...part }));
    }

    /** Toggles one value of a multi-value filter (chip buttons). */
    toggle<K extends ArrayKey>(key: K, value: PropertyFilterState[K][number]) {
        this.state.update((f) => {
            const current = f[key] as (typeof value)[];
            const next = current.includes(value) ? current.filter((v) => v !== value) : [...current, value];
            return { ...f, [key]: next };
        });
    }

    isOn<K extends ArrayKey>(key: K, value: PropertyFilterState[K][number]): boolean {
        return (this.state()[key] as (typeof value)[]).includes(value);
    }

    onAreasChange(areaIds: number[]) {
        // drop zones that no longer belong to a chosen area
        const allowed = areaIds.length ? new Set(this.rows().filter((p) => areaIds.includes(p.areaId)).map((p) => p.zoneId)) : null;
        this.state.update((f) => ({ ...f, areaIds, zoneIds: allowed ? f.zoneIds.filter((z) => allowed.has(z)) : f.zoneIds }));
    }

    /** Custom min/max: a min above the max is swapped so the range still makes sense. */
    setRange(kind: 'size' | 'price', which: 'min' | 'max', value: number | null) {
        const minKey = kind === 'size' ? 'sizeMin' : 'priceMin';
        const maxKey = kind === 'size' ? 'sizeMax' : 'priceMax';
        const v = value != null && value >= 0 ? value : null;
        this.state.update((f) => {
            let min = which === 'min' ? v : f[minKey];
            let max = which === 'max' ? v : f[maxKey];
            if (min != null && max != null && min > max) [min, max] = [max, min];
            return { ...f, [minKey]: min, [maxKey]: max };
        });
    }

    onAddedRange(range: Date[] | null) {
        const from = range?.[0] ? new Date(range[0]).setHours(0, 0, 0, 0) : null;
        const to = range?.[1] ? new Date(range[1]).setHours(0, 0, 0, 0) : null;
        this.patch({ addedFrom: from, addedTo: to });
    }

    clearChip(chip: ActiveChip) {
        this.patch(chip.clear);
    }

    clearAll() {
        this.state.set({ ...emptyPropertyFilter(), forPurpose: this.purpose(), priceUnit: this.state().priceUnit });
    }

    private rangeText(min: number | null, max: number | null, unit: string) {
        if (min != null && max != null) return `${min}–${max} ${unit}`;
        return min != null ? `≥ ${min} ${unit}` : `≤ ${max} ${unit}`;
    }

    private countBy<T>(rows: ProductBasicInfo[], pick: (p: ProductBasicInfo) => { value: T; label: string }[]): CountedOption<T>[] {
        const map = new Map<T, CountedOption<T>>();
        for (const p of rows) {
            for (const { value, label } of pick(p)) {
                const hit = map.get(value);
                if (hit) hit.count++;
                else map.set(value, { value, label: label || String(value), count: 1 });
            }
        }
        return [...map.values()].sort((a, b) => a.label.localeCompare(b.label));
    }
}
