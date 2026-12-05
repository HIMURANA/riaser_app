import { LeadSourceStore } from '@/store/lead/lead-source.store';
import { Pipe, PipeTransform, inject, effect } from '@angular/core';

@Pipe({
    name: 'leadSourceName',
    standalone: true,
    pure: false // important: re-evaluates when signals update
})
export class LeadSourcePipe implements PipeTransform {
    private store = inject(LeadSourceStore);

    transform(id: number): string {
        const sources = this.store.LeadSources(); // signal value
        const source = sources.find((u) => u.id == id);
        return source ? (source.name ?? '') : '';
    }
}
