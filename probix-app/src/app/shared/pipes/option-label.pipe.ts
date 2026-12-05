import { Pipe, PipeTransform } from '@angular/core';
import { OptionItem } from '@/product/models/product.model';

@Pipe({
    name: 'optionLabel',
    standalone: true
})
export class OptionLabelPipe implements PipeTransform {
    transform(value: string | number, options: OptionItem[]): string {
        if (!options || value === null || value === undefined) return '';
        const match = options.find((opt) => opt.value == value);
        return match ? match.label : '';
    }
}
