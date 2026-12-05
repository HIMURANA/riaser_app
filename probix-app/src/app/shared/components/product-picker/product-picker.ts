import { environment } from '@/environments/environment';
import { HttpClient } from '@angular/common/http';
import { Component, Injectable, computed, effect, forwardRef, inject, input, signal } from '@angular/core';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';
import { MultiSelectModule } from 'primeng/multiselect';
import { SelectModule } from 'primeng/select';

const API_BASE = environment.apiBaseUrl;

/**
 * Which products a picker offers, as the `status` filter of GET product/options (the light list for dropdowns):
 * - onboarded: ProductOnboardStatus.ApproveOnboard (8), the products a seller can sell (token, registration).
 * - listed: ProductOnboardStatus.All (0), every product approved for listing and not rejected or sold out (statuses 2-8).
 *   A client can be shown one of these before it is fully onboarded, so visits use this list.
 */
export type ProductScope = 'onboarded' | 'listed';
const SCOPE_STATUS: Record<ProductScope, number> = { onboarded: 8, listed: 0 };

export interface ProductOption {
    value: number;
    label: string;
    /** "2200 sqft" / "5 katha"; empty when the product has no size. Used by the detailed picker. */
    size?: string;
    /** "Bashundhara · Sell": the group a detailed picker files the product under. */
    group?: string;
}

interface ProductRow {
    id: number;
    propertyId?: string | null;
    houseNo?: string | null;
    road?: string | null;
    areaName?: string | null;
    zoneName?: string | null;
    size?: string | number | null;
    landSize?: string | number | null;
    measurementUnitName?: string | null;
    purpose?: string | number | null;
    branchName?: string | null;
}

const PURPOSE_LABEL: Record<string, string> = { '1': 'Sell', '2': 'Rent', '3': 'Land', sell: 'Sell', rent: 'Rent', land: 'Land' };
const PURPOSE_ORDER = ['Sell', 'Rent', 'Land', 'Other'];

/** "2200 sqft", "5 katha". The unit is shortened so a search for "2200 sqft" or just "2200" finds it. */
function sizeLabel(p: ProductRow): string {
    const size = String(p.size ?? p.landSize ?? '').trim();
    if (!size || size === '0') return '';
    const unit = (p.measurementUnitName ?? '').trim();
    const short = /square\s*f(ee|oo)t|sq\.?\s*ft|sft/i.test(unit) ? 'sqft' : unit.toLowerCase();
    return short ? `${size} ${short}` : size;
}

function groupLabel(p: ProductRow): string {
    const purpose = PURPOSE_LABEL[String(p.purpose ?? '').toLowerCase()] ?? 'Other';
    return `${(p.branchName ?? '').trim() || 'No branch'} · ${purpose}`;
}

/** Label used everywhere a product is shown in a picker or list: "PI-1234 — House 5, Road 3, Uttara". */
export function productLabel(p: ProductRow): string {
    const place = [p.houseNo ? `House ${p.houseNo}` : '', p.road, p.zoneName || p.areaName].filter((v) => !!v).join(', ');
    return `${p.propertyId || '#' + p.id}${place ? ' — ' + place : ''}`;
}

class ProductList {
    readonly options = signal<ProductOption[]>([]);
    readonly loading = signal(false);
    readonly failed = signal(false);
    loaded = false;
}

/** Loads each product list once and shares it with every picker on screen. */
@Injectable({ providedIn: 'root' })
export class ProductOptionsService {
    private http = inject(HttpClient);

    private readonly lists: Record<ProductScope, ProductList> = { onboarded: new ProductList(), listed: new ProductList() };

    options = (scope: ProductScope) => this.lists[scope].options();
    loading = (scope: ProductScope) => this.lists[scope].loading();
    failed = (scope: ProductScope) => this.lists[scope].failed();

    load(scope: ProductScope, force = false) {
        const list = this.lists[scope];
        if ((list.loaded && !force) || list.loading()) return;
        list.loading.set(true);
        list.failed.set(false);
        this.http.get<{ success: boolean; data: ProductRow[] }>(`${API_BASE}/product/options?status=${SCOPE_STATUS[scope]}`).subscribe({
            next: (res) => {
                if (res.success) {
                    list.options.set((res.data ?? []).map((p) => ({ value: p.id, label: productLabel(p), size: sizeLabel(p), group: groupLabel(p) })));
                    list.loaded = true;
                } else {
                    list.failed.set(true);
                }
                list.loading.set(false);
            },
            error: () => {
                list.failed.set(true);
                list.loading.set(false);
            }
        });
    }
}

/**
 * Product dropdown with search. `multiple` picks several (number[]), otherwise one (number | null).
 * `extra` adds products that are not in the list any more but must stay selectable (e.g. the one already registered).
 * `scope` chooses the list: 'onboarded' (default) or 'listed' (everything approved for listing).
 * `detailed` groups the products by branch and purpose (Sell / Rent / Land) and adds the size to each label, so a
 * product can be found by its size ("2200"). Each group opens and closes from its header: groups start closed, the
 * chosen products stay visible in a closed group, and typing in the search box opens every group that has a match.
 */
@Component({
    selector: 'app-product-picker',
    imports: [FormsModule, MultiSelectModule, SelectModule],
    providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => ProductPicker), multi: true }],
    template: `
        @if (multiple()) {
            <p-multiselect
                [options]="detailed() ? groups() : all()"
                [group]="detailed()"
                optionGroupLabel="label"
                optionGroupChildren="items"
                optionLabel="label"
                optionValue="value"
                [ngModel]="multiValue()"
                (ngModelChange)="changeMulti($event)"
                (onBlur)="touch()"
                [disabled]="disabled()"
                [invalid]="invalid()"
                [filter]="true"
                filterBy="label"
                [showClear]="true"
                [loading]="svc.loading(scope())"
                [placeholder]="placeholder()"
                display="chip"
                [showToggleAll]="!detailed()"
                appendTo="body"
                styleClass="w-full"
                class="w-full"
                (onFilter)="filterText.set($event.filter ?? '')"
            >
                <ng-template #group let-g>
                    <button type="button" class="flex items-center gap-2 w-full bg-transparent border-0 p-0 text-left font-semibold cursor-pointer text-inherit" [attr.aria-expanded]="isOpen(g.key)" (click)="toggle(g.key, $event)">
                        <i class="pi text-xs" [class.pi-chevron-down]="isOpen(g.key)" [class.pi-chevron-right]="!isOpen(g.key)"></i>
                        <span>{{ g.label }}</span>
                    </button>
                </ng-template>
            </p-multiselect>
        } @else {
            <p-select
                [options]="detailed() ? groups() : all()"
                [group]="detailed()"
                optionGroupLabel="label"
                optionGroupChildren="items"
                optionLabel="label"
                optionValue="value"
                [ngModel]="singleValue()"
                (ngModelChange)="changeSingle($event)"
                (onBlur)="touch()"
                [disabled]="disabled()"
                [invalid]="invalid()"
                [filter]="true"
                filterBy="label"
                [showClear]="true"
                [loading]="svc.loading(scope())"
                [placeholder]="placeholder()"
                appendTo="body"
                styleClass="w-full"
                class="w-full"
                (onFilter)="filterText.set($event.filter ?? '')"
            >
                <ng-template #group let-g>
                    <button type="button" class="flex items-center gap-2 w-full bg-transparent border-0 p-0 text-left font-semibold cursor-pointer text-inherit" [attr.aria-expanded]="isOpen(g.key)" (click)="toggle(g.key, $event)">
                        <i class="pi text-xs" [class.pi-chevron-down]="isOpen(g.key)" [class.pi-chevron-right]="!isOpen(g.key)"></i>
                        <span>{{ g.label }}</span>
                    </button>
                </ng-template>
            </p-select>
        }
        @if (svc.failed(scope())) {
            <small class="text-red-500">Couldn't load products. <a class="underline cursor-pointer" (click)="svc.load(scope(), true)">Retry</a></small>
        }
    `
})
export class ProductPicker implements ControlValueAccessor {
    svc = inject(ProductOptionsService);

    multiple = input(true);
    placeholder = input('Choose product');
    invalid = input(false);
    extra = input<ProductOption[]>([]);
    scope = input<ProductScope>('onboarded');
    detailed = input(false);

    multiValue = signal<number[]>([]);
    singleValue = signal<number | null>(null);
    disabled = signal(false);

    all = computed(() => {
        const base = this.svc.options(this.scope());
        const known = new Set(base.map((o) => o.value));
        return [...this.extra().filter((o) => !known.has(o.value)), ...base];
    });

    /** Group keys the user opened. Groups start closed so a long list reads as a short list of headers. */
    private opened = signal<ReadonlySet<string>>(new Set());
    /** Text in the dropdown's search box: while it is not empty every group is open, so matches are never hidden. */
    filterText = signal('');

    isOpen(key: string): boolean {
        return this.filterText().trim().length > 0 || this.opened().has(key);
    }

    toggle(key: string, event: Event) {
        event.stopPropagation();
        if (this.filterText().trim()) return; // searching: all groups are open
        this.opened.update((set) => {
            const next = new Set(set);
            if (next.has(key)) next.delete(key);
            else next.add(key);
            return next;
        });
    }

    /** What the dropdown shows: a closed group keeps only its chosen products (so they stay visible and keep their label). */
    groups = computed(() => {
        const chosen = new Set<number>(this.multiple() ? this.multiValue() : this.singleValue() != null ? [this.singleValue()!] : []);
        return this.allGroups().map((g) => (this.isOpen(g.key) ? g : { ...g, items: g.items.filter((o) => chosen.has(o.value)) }));
    });

    /** Detailed picker: "Branch · Sell" groups (branch A-Z, then Sell, Rent, Land), labels carry the size. */
    private allGroups = computed(() => {
        const map = new Map<string, ProductOption[]>();
        for (const o of this.all()) {
            const key = o.group ?? 'Other';
            const item = { ...o, label: o.size ? `${o.label} · ${o.size}` : o.label };
            const list = map.get(key);
            if (list) list.push(item);
            else map.set(key, [item]);
        }
        const rank = (label: string) => {
            const [branch, purpose] = label.split(' · ');
            return { branch: branch ?? '', purpose: Math.max(0, PURPOSE_ORDER.indexOf(purpose ?? 'Other')) };
        };
        return [...map.entries()]
            .map(([label, items]) => ({ label: `${label} (${items.length})`, key: label, items }))
            .sort((a, b) => {
                const x = rank(a.key);
                const y = rank(b.key);
                return x.branch.localeCompare(y.branch) || x.purpose - y.purpose;
            });
    });

    private onChange: (v: number[] | number | null) => void = () => {};
    private onTouched: () => void = () => {};

    constructor() {
        // inputs are not set yet in the constructor: load once the scope is known (and again if it changes)
        effect(() => this.svc.load(this.scope()));
    }

    writeValue(v: number[] | number | null): void {
        if (this.multiple()) this.multiValue.set(Array.isArray(v) ? v : v != null ? [v] : []);
        else this.singleValue.set(Array.isArray(v) ? (v[0] ?? null) : (v ?? null));
    }
    registerOnChange(fn: (v: number[] | number | null) => void): void {
        this.onChange = fn;
    }
    registerOnTouched(fn: () => void): void {
        this.onTouched = fn;
    }
    setDisabledState(isDisabled: boolean): void {
        this.disabled.set(isDisabled);
    }

    changeMulti(v: number[] | null) {
        this.multiValue.set(v ?? []);
        this.onChange(v ?? []);
    }
    changeSingle(v: number | null) {
        this.singleValue.set(v);
        this.onChange(v);
    }
    touch() {
        this.onTouched();
    }
}
