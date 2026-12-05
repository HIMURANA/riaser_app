import { Component, forwardRef, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

const DIRECTIONS = ['North', 'North-East', 'East', 'South-East', 'South', 'South-West', 'West', 'North-West'];
const VIEWS = ['Lake View', 'Corner View'];

/**
 * Pick every side a property faces (a corner plot can face four ways) plus any view. One tap toggles a chip, all options stay visible.
 * The form value is a comma-separated string ("North, East, Lake View") so it fits the existing `facing` column and API.
 */
@Component({
    selector: 'app-facing-picker',
    providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => FacingPicker), multi: true }],
    template: `
        <div class="flex flex-col gap-3" role="group" aria-label="Facing">
            <div class="grid grid-cols-2 sm:grid-cols-4 gap-2">
                @for (o of directions; track o) {
                <button type="button" [class]="chip(o)" [attr.aria-pressed]="has(o)" [disabled]="disabled()" (click)="toggle(o)">
                    @if (has(o)) { <i class="pi pi-check text-xs"></i> }{{ o }}
                </button>
                }
            </div>
            <div class="flex flex-wrap gap-2 items-center">
                <span class="text-xs text-muted-color">View</span>
                @for (o of views; track o) {
                <button type="button" [class]="chip(o)" [attr.aria-pressed]="has(o)" [disabled]="disabled()" (click)="toggle(o)">
                    @if (has(o)) { <i class="pi pi-check text-xs"></i> }{{ o }}
                </button>
                }
            </div>
            <div class="text-xs text-muted-color">{{ selected().length ? selected().length + ' selected' : 'Tap all that apply' }}</div>
        </div>
    `
})
export class FacingPicker implements ControlValueAccessor {
    directions = DIRECTIONS;
    views = VIEWS;
    selected = signal<string[]>([]);
    disabled = signal(false);

    private onChange: (v: string | null) => void = () => {};
    private onTouched: () => void = () => {};

    has = (o: string) => this.selected().includes(o);

    chip(o: string): string {
        const base = 'flex items-center justify-center gap-1 px-3 py-2 rounded-lg border text-sm cursor-pointer transition-colors disabled:opacity-50 ';
        return base + (this.has(o)
            ? 'border-primary bg-primary text-primary-contrast font-medium'
            : 'border-surface-300 dark:border-surface-600 hover:bg-surface-100 dark:hover:bg-surface-800');
    }

    toggle(o: string) {
        const next = this.has(o) ? this.selected().filter((x) => x !== o) : [...this.selected(), o];
        // Keep a steady order (directions, then views) whatever order they were tapped in.
        const order = [...DIRECTIONS, ...VIEWS];
        next.sort((a, b) => order.indexOf(a) - order.indexOf(b));
        this.selected.set(next);
        this.onChange(next.length ? next.join(', ') : null);
        this.onTouched();
    }

    writeValue(v: string | null): void {
        this.selected.set((v ?? '').split(',').map((s) => s.trim()).filter(Boolean));
    }
    registerOnChange(fn: (v: string | null) => void): void { this.onChange = fn; }
    registerOnTouched(fn: () => void): void { this.onTouched = fn; }
    setDisabledState(d: boolean): void { this.disabled.set(d); }
}
