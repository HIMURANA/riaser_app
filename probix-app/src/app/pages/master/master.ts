import { Component, signal } from '@angular/core';
import { TabsModule } from 'primeng/tabs';
import { CommonModule } from '@angular/common';
import { DeveloperCompanyComponent } from './developer-company/developer-company.component';
import { ZoneComponent } from './zone/zone.component';
import { AreaComponent } from './area/area.component';

@Component({
    selector: 'app-master-settings',
    standalone: true,
    imports: [CommonModule, TabsModule, DeveloperCompanyComponent, ZoneComponent, AreaComponent],
    template: `
        <div class="card">
            <div class="font-semibold text-xl mb-4">Master Settings</div>
            <p-tabs [value]="activeTab()" (valueChange)="activeTab.set('' + $event)">
                <p-tablist>
                    <p-tab value="0">
                        <i class="pi pi-building mr-2"></i>
                        Developer Company
                    </p-tab>
                    <p-tab value="1">
                        <i class="pi pi-map mr-2"></i>
                        Zone
                    </p-tab>
                    <p-tab value="2">
                        <i class="pi pi-map-marker mr-2"></i>
                        Area
                    </p-tab>
                </p-tablist>
                <p-tabpanels>
                    <p-tabpanel value="0">
                        <app-developer-company></app-developer-company>
                    </p-tabpanel>
                    <p-tabpanel value="1">
                        @if (activeTab() === '1') {
                        <app-zone></app-zone>
                        }
                    </p-tabpanel>
                    <p-tabpanel value="2">
                        @if (activeTab() === '2') {
                        <app-area></app-area>
                        }
                    </p-tabpanel>
                </p-tabpanels>
            </p-tabs>
        </div>
    `
})
export class MasterSettingsComponent {
    /** Zone and Area load their data only when their tab is opened, so they always show fresh rows. */
    activeTab = signal('0');
}
