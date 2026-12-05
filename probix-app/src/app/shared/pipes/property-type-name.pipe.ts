import { MasterDataStore } from '@/store/master/master-data.store';
import { Pipe, PipeTransform, inject, effect } from '@angular/core';

@Pipe({
    name: 'propertyTypeName',
    standalone: true,
    pure: false // important: re-evaluates when signals update
})
export class propertyTypeNamePipe implements PipeTransform {
    private store = inject(MasterDataStore);

    transform(id: number): string {
        const propertyTypes = this.store.items().propertyTypes; // signal value
        const propertyType = propertyTypes.find((p) => p.id == id);
        return propertyType ? (propertyType.name ?? '') : '';
    }
}
