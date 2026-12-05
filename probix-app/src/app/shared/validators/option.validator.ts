import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

type Option<T> = { value: T; label: string };

export function optionValidator<T>(options: readonly Option<T>[]): ValidatorFn {
    const validSet = new Set(options.map((o) => o.value)); // do mapping once
    return (control: AbstractControl): ValidationErrors | null => {
        const value = control.value;
        if (value === null || value === undefined) {
            return null; // allow empty unless Validators.required is also added
        }
        return validSet.has(value) ? null : { invalidOption: { value } };
    };
}
