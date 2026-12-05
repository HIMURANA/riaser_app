import { effect, signal, WritableSignal } from '@angular/core';

import { ProductBasicInfo, PurposeEnum } from '@/product/models/product.model';

/**
 * Client-side filters for the product lists (Product / Follow Up, Listing / Sold Out, Rejected).
 * `GET product/basic` already returns every row the role may see, so filtering happens in the browser.
 */
export interface PropertyFilterState {
    areaIds: number[];
    zoneIds: number[];
    developerIds: number[];
    propertyTypeIds: number[];

    /** Preset band keys (see sizeBands / priceBands); several bands = their union. */
    sizeBands: string[];
    sizeMin: number | null;
    sizeMax: number | null;

    priceBands: string[];
    priceMin: number | null;
    priceMax: number | null;
    /** Unit the custom price min/max is typed in. Rent is always plain BDT. */
    priceUnit: PriceUnit;
    /** Products without an asking price: 'yes' = only priced, 'no' = only unpriced. */
    hasPrice: 'yes' | 'no' | null;

    beds: string[];
    baths: string[];
    parkings: string[];

    facings: string[];
    constructionStatuses: number[];
    registrationStatuses: number[];
    occupancy: 'occupied' | 'vacant' | null;
    handoverYears: number[];
    servantRoom: boolean;
    titasGas: boolean;
    electricityBackup: boolean;

    /** Unix ms, inclusive day bounds. */
    addedFrom: number | null;
    addedTo: number | null;

    /** Purpose the size/price bands were picked for; bands differ per purpose, so they reset when it changes. */
    forPurpose: string | null;
}

export type PriceUnit = 'lakh' | 'crore';

export interface RangeBand {
    key: string;
    label: string;
    min: number;
    /** Exclusive upper bound; null = no upper bound. */
    max: number | null;
}

export const LAKH = 100_000;
export const CRORE = 10_000_000;

export const emptyPropertyFilter = (): PropertyFilterState => ({
    areaIds: [],
    zoneIds: [],
    developerIds: [],
    propertyTypeIds: [],
    sizeBands: [],
    sizeMin: null,
    sizeMax: null,
    priceBands: [],
    priceMin: null,
    priceMax: null,
    priceUnit: 'lakh',
    hasPrice: null,
    beds: [],
    baths: [],
    parkings: [],
    facings: [],
    constructionStatuses: [],
    registrationStatuses: [],
    occupancy: null,
    handoverYears: [],
    servantRoom: false,
    titasGas: false,
    electricityBackup: false,
    addedFrom: null,
    addedTo: null,
    forPurpose: null
});

/** Clears the size and price parts (their bands and units depend on the purpose). */
export const withoutSizeAndPrice = (f: PropertyFilterState, forPurpose: string | null): PropertyFilterState => ({
    ...f,
    sizeBands: [],
    sizeMin: null,
    sizeMax: null,
    priceBands: [],
    priceMin: null,
    priceMax: null,
    forPurpose
});

// ── Preset bands (chosen from the live data spread, Nov 2026) ──────────────────────────────────────────

/** Flats (Sell / Rent), sqft. Most stock is 1000–2500 sqft. */
const SQFT_BANDS: RangeBand[] = [
    { key: 's0', label: 'Under 1000', min: 0, max: 1000 },
    { key: 's1', label: '1000–1500', min: 1000, max: 1500 },
    { key: 's2', label: '1500–2000', min: 1500, max: 2000 },
    { key: 's3', label: '2000–2500', min: 2000, max: 2500 },
    { key: 's4', label: '2500–3000', min: 2500, max: 3000 },
    { key: 's5', label: '3000–5000', min: 3000, max: 5000 },
    { key: 's6', label: '5000+', min: 5000, max: null }
];

/** Land, katha. Most plots are 3–10 katha. */
const KATHA_BANDS: RangeBand[] = [
    { key: 'k0', label: 'Under 3 katha', min: 0, max: 3 },
    { key: 'k1', label: '3–5 katha', min: 3, max: 5 },
    { key: 'k2', label: '5–10 katha', min: 5, max: 10 },
    { key: 'k3', label: '10–20 katha', min: 10, max: 20 },
    { key: 'k4', label: '20+ katha', min: 20, max: null }
];

/** Sell, total price. Most stock is 1.2–3 crore. */
const SELL_PRICE_BANDS: RangeBand[] = [
    { key: 'p0', label: 'Under 50 L', min: 0, max: 50 * LAKH },
    { key: 'p1', label: '50 L – 1 Cr', min: 50 * LAKH, max: CRORE },
    { key: 'p2', label: '1 – 1.2 Cr', min: CRORE, max: 1.2 * CRORE },
    { key: 'p3', label: '1.2 – 1.5 Cr', min: 1.2 * CRORE, max: 1.5 * CRORE },
    { key: 'p4', label: '1.5 – 2 Cr', min: 1.5 * CRORE, max: 2 * CRORE },
    { key: 'p5', label: '2 – 3 Cr', min: 2 * CRORE, max: 3 * CRORE },
    { key: 'p6', label: '3 – 5 Cr', min: 3 * CRORE, max: 5 * CRORE },
    { key: 'p7', label: '5 Cr+', min: 5 * CRORE, max: null }
];

/** Land, price per katha. Most plots ask 50 L – 1.5 Cr per katha. */
const LAND_PRICE_BANDS: RangeBand[] = [
    { key: 'l0', label: 'Under 50 L', min: 0, max: 50 * LAKH },
    { key: 'l1', label: '50 – 80 L', min: 50 * LAKH, max: 80 * LAKH },
    { key: 'l2', label: '80 L – 1 Cr', min: 80 * LAKH, max: CRORE },
    { key: 'l3', label: '1 – 1.2 Cr', min: CRORE, max: 1.2 * CRORE },
    { key: 'l4', label: '1.2 – 1.5 Cr', min: 1.2 * CRORE, max: 1.5 * CRORE },
    { key: 'l5', label: '1.5 – 2 Cr', min: 1.5 * CRORE, max: 2 * CRORE },
    { key: 'l6', label: '2 Cr+', min: 2 * CRORE, max: null }
];

/** Rent, BDT per month. */
const RENT_PRICE_BANDS: RangeBand[] = [
    { key: 'r0', label: 'Under 25K', min: 0, max: 25_000 },
    { key: 'r1', label: '25K – 40K', min: 25_000, max: 40_000 },
    { key: 'r2', label: '40K – 60K', min: 40_000, max: 60_000 },
    { key: 'r3', label: '60K – 1 L', min: 60_000, max: LAKH },
    { key: 'r4', label: '1 L+', min: LAKH, max: null }
];

export const isLand = (purpose: string | null | undefined) => purpose === PurposeEnum.Land;
export const isRent = (purpose: string | null | undefined) => purpose === PurposeEnum.Rent;

export const sizeBands = (purpose: string | null | undefined): RangeBand[] => (isLand(purpose) ? KATHA_BANDS : SQFT_BANDS);
export const sizeUnitLabel = (purpose: string | null | undefined) => (isLand(purpose) ? 'katha' : 'sqft');

export const priceBands = (purpose: string | null | undefined): RangeBand[] => (isLand(purpose) ? LAND_PRICE_BANDS : isRent(purpose) ? RENT_PRICE_BANDS : SELL_PRICE_BANDS);
export const priceLabel = (purpose: string | null | undefined) => (isLand(purpose) ? 'Price per katha' : isRent(purpose) ? 'Monthly rent' : 'Price');

export const COUNT_CHIPS = ['1', '2', '3', '4', '5+'];
export const PARKING_CHIPS = ['0', '1', '2', '3+'];

// ── Value readers ──────────────────────────────────────────────────────────────────────────────────

const toNumber = (v: unknown): number | null => {
    if (v == null || v === '') return null;
    const n = Number(String(v).replace(/,/g, '').trim());
    return Number.isFinite(n) ? n : null;
};

/** Land size unit ids → katha factor (measurement_units: 1 Katha, 2 Bigha, 3 Decimal). Unknown units count as katha. */
const KATHA_FACTOR: Record<number, number> = { 1: 1, 2: 20, 3: 1 / 1.65 };

/** Size in the unit the filter uses: katha for land, sqft otherwise. */
export const sizeOf = (p: ProductBasicInfo, purpose: string | null | undefined): number | null => {
    if (!isLand(purpose)) return toNumber(p.size);
    const v = toNumber(p.landSize);
    return v == null ? null : v * (KATHA_FACTOR[p.landMouUnitId] ?? 1);
};

/**
 * Asking price in BDT. For Sell and Land a value below 1,000 was typed in lakh (e.g. "115" = 1.15 crore),
 * so it is read as lakh. The stored value is not changed.
 */
export const priceOf = (p: ProductBasicInfo, purpose: string | null | undefined): number | null => {
    const v = toNumber(p.askingPrice);
    if (v == null || v <= 0) return null;
    return !isRent(purpose) && v < 1000 ? v * LAKH : v;
};

/** Handover year: stored as an ISO date at local (UTC+6) midnight of 1 Jan, e.g. 2025-12-31T18:00Z = 2026. */
export const handoverYearOf = (p: ProductBasicInfo): number | null => {
    if (!p.handoverYear) return null;
    const asNumber = Number(p.handoverYear);
    if (Number.isInteger(asNumber) && asNumber > 1900 && asNumber < 2200) return asNumber;
    const t = Date.parse(p.handoverYear);
    return Number.isNaN(t) ? null : new Date(t + 6 * 3600_000).getUTCFullYear();
};

export const facingsOf = (p: ProductBasicInfo): string[] =>
    (p.facing ?? '')
        .split(',')
        .map((f) => f.trim())
        .filter(Boolean);

const countMatches = (raw: string | null | undefined, chips: string[], noneMeansZero = false): boolean => {
    const n = toNumber(raw) ?? (noneMeansZero ? 0 : null);
    if (n == null) return false;
    return chips.some((c) => (c.endsWith('+') ? n >= Number(c.slice(0, -1)) : n === Number(c)));
};

const inBands = (v: number, keys: string[], bands: RangeBand[]) => bands.some((b) => keys.includes(b.key) && v >= b.min && (b.max == null || v < b.max));

const unitFactor = (purpose: string | null | undefined, unit: PriceUnit) => (isRent(purpose) ? 1 : unit === 'crore' ? CRORE : LAKH);

// ── Apply ──────────────────────────────────────────────────────────────────────────────────────────

export function applyPropertyFilter(rows: ProductBasicInfo[], f: PropertyFilterState, purpose: string | null | undefined): ProductBasicInfo[] {
    // Size/price picked for another purpose (bands differ) are ignored until the panel clears them.
    if (f.forPurpose != null && f.forPurpose !== purpose) f = withoutSizeAndPrice(f, f.forPurpose);
    if (!activeFilterCount(f)) return rows;

    const sBands = sizeBands(purpose);
    const pBands = priceBands(purpose);
    const factor = unitFactor(purpose, f.priceUnit);
    const priceMin = f.priceMin != null ? f.priceMin * factor : null;
    const priceMax = f.priceMax != null ? f.priceMax * factor : null;
    const addedTo = f.addedTo != null ? f.addedTo + 86_400_000 - 1 : null; // whole end day

    return rows.filter((p) => {
        if (f.areaIds.length && !f.areaIds.includes(p.areaId)) return false;
        if (f.zoneIds.length && !f.zoneIds.includes(p.zoneId)) return false;
        if (f.developerIds.length && (p.developerId == null || !f.developerIds.includes(p.developerId))) return false;
        if (f.propertyTypeIds.length && !f.propertyTypeIds.includes(p.propertyTypeId)) return false;

        if (f.sizeBands.length || f.sizeMin != null || f.sizeMax != null) {
            const s = sizeOf(p, purpose);
            if (s == null) return false;
            if (f.sizeBands.length && !inBands(s, f.sizeBands, sBands)) return false;
            if (f.sizeMin != null && s < f.sizeMin) return false;
            if (f.sizeMax != null && s > f.sizeMax) return false;
        }

        const price = priceOf(p, purpose);
        if (f.hasPrice === 'yes' && price == null) return false;
        if (f.hasPrice === 'no' && price != null) return false;
        if (f.priceBands.length || priceMin != null || priceMax != null) {
            if (price == null) return false;
            if (f.priceBands.length && !inBands(price, f.priceBands, pBands)) return false;
            if (priceMin != null && price < priceMin) return false;
            if (priceMax != null && price > priceMax) return false;
        }

        if (f.beds.length && !countMatches(p.bedRoom, f.beds)) return false;
        if (f.baths.length && !countMatches(p.bathRoom, f.baths)) return false;
        if (f.parkings.length && !countMatches(p.parking, f.parkings, true)) return false;

        if (f.facings.length) {
            const own = facingsOf(p);
            if (!f.facings.some((x) => own.includes(x))) return false;
        }
        if (f.constructionStatuses.length && (p.constructionStatus == null || !f.constructionStatuses.includes(Number(p.constructionStatus)))) return false;
        if (f.registrationStatuses.length && (p.registrationStatus == null || !f.registrationStatuses.includes(Number(p.registrationStatus)))) return false;
        if (f.occupancy === 'occupied' && p.isOccupied !== true) return false;
        if (f.occupancy === 'vacant' && p.isOccupied === true) return false;
        if (f.handoverYears.length) {
            const y = handoverYearOf(p);
            if (y == null || !f.handoverYears.includes(y)) return false;
        }
        if (f.servantRoom && p.servantRoom !== true) return false;
        if (f.titasGas && p.titasGas !== true) return false;
        if (f.electricityBackup && p.electricityBackup !== true) return false;

        if (f.addedFrom != null && p.createdAt < f.addedFrom) return false;
        if (addedTo != null && p.createdAt > addedTo) return false;
        return true;
    });
}

/** Number of filter groups in use (shown on the Filters button). */
export function activeFilterCount(f: PropertyFilterState): number {
    return [
        f.areaIds.length,
        f.zoneIds.length,
        f.developerIds.length,
        f.propertyTypeIds.length,
        f.sizeBands.length || f.sizeMin != null || f.sizeMax != null,
        f.priceBands.length || f.priceMin != null || f.priceMax != null,
        f.hasPrice,
        f.beds.length,
        f.baths.length,
        f.parkings.length,
        f.facings.length,
        f.constructionStatuses.length,
        f.registrationStatuses.length,
        f.occupancy,
        f.handoverYears.length,
        f.servantRoom,
        f.titasGas,
        f.electricityBackup,
        f.addedFrom != null || f.addedTo != null
    ].filter(Boolean).length;
}

// ── Persistence ────────────────────────────────────────────────────────────────────────────────────

const STORAGE_PREFIX = 'probix.propertyFilter.';

function readStored(key: string): PropertyFilterState {
    try {
        const raw = sessionStorage.getItem(STORAGE_PREFIX + key);
        if (!raw) return emptyPropertyFilter();
        const parsed = JSON.parse(raw) as Partial<PropertyFilterState>;
        return { ...emptyPropertyFilter(), ...parsed };
    } catch {
        return emptyPropertyFilter();
    }
}

/**
 * Filter state for one list page, kept in sessionStorage so it survives opening the edit page and coming back.
 * Call from an injection context (a component field initialiser).
 */
export function propertyFilterState(key: string): WritableSignal<PropertyFilterState> {
    const state = signal<PropertyFilterState>(readStored(key));
    effect(() => {
        try {
            sessionStorage.setItem(STORAGE_PREFIX + key, JSON.stringify(state()));
        } catch {
            /* storage full or blocked: filters just won't persist */
        }
    });
    return state;
}
