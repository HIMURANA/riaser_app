import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageModule } from 'primeng/message';
import { TextareaModule } from 'primeng/textarea';
import { FollowUpTypeOptions } from '@/product/models/product.model';

/** Field values of the "next follow-up" block. */
export interface NextFollowUpValue {
    nextType: string | null;
    nextDate: Date | null;
    nextNote: string | null;
}

/** The date must still be in the future when the seller saves. */
function futureDate(control: AbstractControl): ValidationErrors | null {
    const value = control.value as Date | null;
    return value && new Date(value).getTime() <= Date.now() ? { past: true } : null;
}

/** Default suggestion: tomorrow at 10:00. */
function tomorrowAtTen(): Date {
    const d = new Date();
    d.setDate(d.getDate() + 1);
    d.setHours(10, 0, 0, 0);
    return d;
}

/** Form group for the block. Add it to a parent form with `form.addControl(...)` or use `nextFollowUpControls`. */
export function nextFollowUpGroup(fb: FormBuilder): FormGroup {
    return fb.group({
        nextType: [null as string | null, [Validators.required]],
        nextDate: [tomorrowAtTen() as Date | null, [Validators.required, futureDate]],
        nextNote: [null as string | null, [Validators.maxLength(500)]]
    });
}

/** The three API fields for the backend (`next_follow_up_*`). */
export function nextFollowUpPayload(value: NextFollowUpValue): { next_follow_up_type: number; next_follow_up_date: number; next_follow_up_remarks: string | null } {
    return {
        next_follow_up_type: Number(value.nextType),
        next_follow_up_date: new Date(value.nextDate as Date).getTime(),
        next_follow_up_remarks: value.nextNote?.trim() || null
    };
}

/** One readable line for the success message, e.g. "Call on Tue 12 Nov, 10:00 AM". */
export function describeNextFollowUp(value: NextFollowUpValue): string {
    const label = FollowUpTypeOptions.find((o) => o.value === value.nextType)?.label ?? 'Follow-up';
    const when = new Date(value.nextDate as Date).toLocaleString('en-GB', { weekday: 'short', day: 'numeric', month: 'short', hour: 'numeric', minute: '2-digit', hour12: true });
    return `${label} on ${when}`;
}

@Component({
    selector: 'next-follow-up',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DatePickerModule, MessageModule, TextareaModule],
    template: `
        <section class="rounded-2xl border border-primary/30 bg-primary/5 p-4 mt-4" [formGroup]="form">
            <h3 class="m-0 mb-1 text-base font-semibold flex items-center gap-2"><i class="pi pi-calendar-plus text-primary"></i> Plan your next follow-up <span class="text-red-500">*</span></h3>
            <p class="m-0 mb-4 text-sm text-muted-color">
                @if (stepName) {
                    Moving to <strong>{{ stepName }}</strong> needs a new follow-up.
                }
                Your current follow-up is marked <strong>done</strong> automatically when you save, and the new one below takes its place. Pick how and when you will contact the client next.
            </p>

            <div class="mb-4">
                <label class="block mb-2 text-sm font-semibold"><span class="inline-flex items-center justify-center w-5 h-5 mr-1 rounded-full bg-primary text-primary-contrast text-xs">1</span> How will you follow up?</label>
                <div class="grid grid-cols-2 sm:grid-cols-5 gap-2" role="radiogroup" aria-label="Follow up type">
                    @for (o of typeOptions; track o.value) {
                        <button
                            type="button"
                            role="radio"
                            [attr.aria-checked]="form.get('nextType')?.value === o.value"
                            class="flex flex-col items-center gap-1 rounded-xl border px-2 py-3 text-sm cursor-pointer transition"
                            [ngClass]="form.get('nextType')?.value === o.value ? 'border-primary bg-primary text-primary-contrast' : 'border-surface-300 dark:border-surface-600 bg-surface-0 dark:bg-surface-800 hover:border-primary'"
                            (click)="setType(o.value)"
                        >
                            <i class="pi text-lg" [ngClass]="iconOf(o.value)"></i>{{ o.label }}
                        </button>
                    }
                </div>
                @if (showError('nextType')) {
                    <p-message severity="error" size="small" variant="simple" styleClass="mt-1">Choose how you will follow up</p-message>
                }
            </div>

            <div class="mb-4">
                <label class="block mb-2 text-sm font-semibold"><span class="inline-flex items-center justify-center w-5 h-5 mr-1 rounded-full bg-primary text-primary-contrast text-xs">2</span> When?</label>
                <p-datepicker appendTo="body" fluid [minDate]="minDate" formControlName="nextDate" dateFormat="dd/mm/yy" placeholder="Follow-up date and time" [showTime]="true" hourFormat="12" showIcon iconDisplay="input" />
                <div class="flex flex-wrap gap-2 mt-2">
                    <p-button label="Tomorrow" size="small" severity="secondary" [outlined]="true" (onClick)="setPreset(1)" />
                    <p-button label="In 3 days" size="small" severity="secondary" [outlined]="true" (onClick)="setPreset(3)" />
                    <p-button label="Next week" size="small" severity="secondary" [outlined]="true" (onClick)="setPreset(7)" />
                </div>
                @if (form.get('nextDate')?.value && !form.get('nextDate')?.errors?.['past']) {
                    <p class="m-0 mt-2 text-sm flex items-center gap-2 text-primary font-medium"><i class="pi pi-clock"></i>{{ form.get('nextDate')?.value | date: 'EEEE, d MMM y' }} at {{ form.get('nextDate')?.value | date: 'h:mm a' }}</p>
                }
                @if (showError('nextDate')) {
                    <p-message severity="error" size="small" variant="simple" styleClass="mt-1">
                        {{ form.get('nextDate')?.errors?.['past'] ? 'Pick a time in the future' : 'Pick the date and time of the next follow-up' }}
                    </p-message>
                }
            </div>

            <div>
                <label class="block mb-2 text-sm font-semibold" for="next-note"><span class="inline-flex items-center justify-center w-5 h-5 mr-1 rounded-full bg-primary text-primary-contrast text-xs">3</span> Note <span class="font-normal text-muted-color">(optional)</span></label>
                <textarea id="next-note" formControlName="nextNote" class="w-full" pTextarea rows="2" maxlength="500" placeholder="What should you talk about next time?"></textarea>
            </div>
        </section>
    `
})
export class NextFollowUp {
    /** Group made by `nextFollowUpGroup()` (controls: nextType, nextDate, nextNote). */
    @Input({ required: true }) form!: FormGroup;
    /** Name of the step the lead is moving to, shown in the instruction. */
    @Input() stepName = '';
    /** True after the user pressed Save, so untouched fields show their errors. */
    @Input() submitted = false;

    typeOptions = FollowUpTypeOptions;
    minDate = new Date(new Date().setHours(0, 0, 0, 0));

    iconOf(type: string): string {
        switch (type) {
            case '1': return 'pi-phone';
            case '2': return 'pi-users';
            case '3': return 'pi-map-marker';
            case '4': return 'pi-image';
            default: return 'pi-comment';
        }
    }

    setType(value: string): void {
        this.form.get('nextType')?.setValue(value);
        this.form.get('nextType')?.markAsTouched();
    }

    setPreset(days: number): void {
        const d = new Date();
        d.setDate(d.getDate() + days);
        d.setHours(10, 0, 0, 0);
        this.form.get('nextDate')?.setValue(d);
        this.form.get('nextDate')?.markAsTouched();
    }

    showError(name: string): boolean {
        const c = this.form.get(name);
        return !!c && c.invalid && (c.touched || this.submitted);
    }
}
