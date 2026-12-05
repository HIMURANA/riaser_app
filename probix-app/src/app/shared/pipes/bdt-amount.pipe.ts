import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
    name: 'bdtAmount',
    standalone: true,
    pure: false
})
export class BdtAmountPipe implements PipeTransform {
    transform(value: number): string {
        if (!value) return '-';

        if (value >= 10000000) {
            const cr = Math.floor(value / 10000000);
            const lac = Math.floor((value % 10000000) / 100000);
            return lac ? `${cr} Cr ${lac} Lac` : `${cr} Cr`;
        }

        if (value >= 100000) {
            const lac = Math.floor(value / 100000);
            const th = Math.floor((value % 100000) / 1000);
            return th ? `${lac} Lac ${th} Thousand` : `${lac} Lac`;
        }

        return value.toLocaleString('en-BD');
    }
}
