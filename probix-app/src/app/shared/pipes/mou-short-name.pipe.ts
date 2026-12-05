import { MasterDataStore } from '@/store/master/master-data.store';
import { Pipe, PipeTransform, inject, effect } from '@angular/core';

@Pipe({
    name: 'mouShortName',
    standalone: true,
    pure: false // important: re-evaluates when signals update
})
export class MouShortNamePipe implements PipeTransform {
    private store = inject(MasterDataStore);

    transform(id: number | null | undefined): string {
        if (id == null) return '';
        const units = this.store.items().measurementUnits;
        const unit = units.find((u) => u.id == id);
        return unit ? (unit.shortName ?? '') : '';
    }
}
