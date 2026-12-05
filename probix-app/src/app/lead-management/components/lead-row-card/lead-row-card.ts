import { Lead, LeadActivityStatus, LeadSteps } from '@/lead-management/models/lead.model';
import { PurposeEnum } from '@/product/models/product.model';
import { FollowUpCountdown } from '@/shared/components/follow-up-countdown/follow-up-countdown';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { LeadSourcePipe } from '@/shared/pipes/lead-source.pipe';
import { MouShortNamePipe } from '@/shared/pipes/mou-short-name.pipe';
import { MasterDataStore } from '@/store/master/master-data.store';
import { LeadSourceStore } from '@/store/lead/lead-source.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { Component, computed, inject, input, output } from '@angular/core';
import { TooltipModule } from 'primeng/tooltip';

/**
 * One lead as a card: who the client is, what they want, where the lead stands (new / assigned / missed / view only)
 * and who has it. Used by the lead list and the to-do list; the page puts its buttons in the [actions] slot.
 * Everything cut short on the card (requirement, remark) opens in full on hover.
 */
@Component({
    selector: 'app-lead-row-card',
    imports: [CommonModule, TooltipModule, BdtAmountPipe, MouShortNamePipe, LeadSourcePipe, FollowUpCountdown],
    templateUrl: './lead-row-card.html',
    styleUrl: './lead-row-card.scss'
})
export class LeadRowCard {
    private usersStore = inject(UsersStore);
    private master = inject(MasterDataStore);
    private sources = inject(LeadSourceStore);

    lead = input.required<Lead>();
    selectable = input(false);
    selected = input(false);
    /** Show the client's phone number and the call button (people allowed to follow up). */
    canCall = input(false);
    /** Show the pipeline stage chip (KYC, Prospect...). */
    showStage = input(false);

    selectedChange = output<boolean>();
    details = output<void>();

    readonly slaMissed = 2;
    readonly slaPending = 0;

    /** Left accent colour: what needs the reader's attention first. */
    tone = computed<'new' | 'assigned' | 'missed' | 'readonly'>(() => {
        const l = this.lead();
        if (l.isReadOnly) return 'readonly';
        if ((l.missedKind ?? 0) > 0) return 'missed';
        return l.leadAssign ? 'assigned' : 'new';
    });

    initials = computed(() =>
        (this.lead().clientInformation?.fullName ?? '?')
            .split(/\s+/)
            .filter(Boolean)
            .slice(0, 2)
            .map((p) => p[0]?.toUpperCase())
            .join('')
    );

    sourceName = computed(() => this.sources.LeadSources().find((s) => s.id == this.lead().sourceId)?.name ?? '');

    owner = computed(() => this.nameOf(this.lead().leadAssign?.assignTo));
    enteredBy = computed(() => this.nameOf(this.lead().createdBy));

    stage = computed(() => {
        const s = this.lead().latestLeadActivity?.status;
        return LeadSteps.find((x) => x.value === s)?.label ?? '';
    });

    /** Purpose as a label + colour chip. */
    purpose = computed(() => {
        const p = String(this.lead().clientRequirement?.purpose);
        if (p === PurposeEnum.Sell) return { label: 'For sale', cls: 'p-sale' };
        if (p === PurposeEnum.Rent) return { label: 'For rent', cls: 'p-rent' };
        if (p === PurposeEnum.Land) return { label: 'Land', cls: 'p-land' };
        return { label: 'N/A', cls: 'p-none' };
    });

    /** Whole requirement as a multi-line tooltip. */
    requirementTip = computed(() => {
        const r = this.lead().clientRequirement;
        if (!r) return '';
        const unit = r.measurementUnitId ? (this.master.items().measurementUnits.find((u) => u.id == r.measurementUnitId)?.shortName ?? '') : '';
        const bdt = new BdtAmountPipe();
        const money = (v: unknown) => (v ? bdt.transform(Number(v)) : '');
        const lines = [
            r.propertyTypeName && `Type: ${r.propertyTypeName}`,
            (r.areaName || r.zone) && `Location: ${[r.areaName, r.zone].filter(Boolean).join(', ')}`,
            (r.minSize || r.maxSize) && `Size: ${[r.minSize, r.maxSize].filter(Boolean).join(' – ')} ${unit}`.trim(),
            (r.minBudget || r.maxBudget) && `Budget: ${[money(r.minBudget), money(r.maxBudget)].filter(Boolean).join(' – ')}`,
            r.bedRoom && `Bedrooms: ${r.bedRoom}`,
            r.bathRoom && `Bathrooms: ${r.bathRoom}`,
            r.balcony && `Balconies: ${r.balcony}`,
            r.parking && `Parking: ${r.parking}`,
            r.facing && `Facing: ${r.facing}`
        ].filter(Boolean);
        return lines.join('\n');
    });

    readOnlyText = computed(() => {
        const l = this.lead();
        if (l.readOnlyReason === 'missed') return 'View only: the first follow-up deadline was missed. It stays here until it is reassigned.';
        if (l.readOnlyReason === 'transferred') return `View only: this lead was transferred to ${this.owner() || 'someone else'}.`;
        if (l.readOnlyReason === 'junk_requested') return 'View only: you asked to junk this lead. The call center will approve the junk or reassign it.';
        return '';
    });

    nameOf(id: number | null | undefined): string {
        if (!id) return '';
        return this.usersStore.users().find((u) => u.user?.id === id)?.user?.name ?? `User #${id}`;
    }

    num(v: unknown): number {
        const n = Number(v);
        return isNaN(n) ? 0 : n;
    }

    toggle(ev: Event) {
        this.selectedChange.emit((ev.target as HTMLInputElement).checked);
    }

    call(phone: string, ev: Event) {
        ev.stopPropagation();
        if (phone) window.location.href = `tel:${phone}`;
    }
}
