import { MasterDataStore } from '@/store/master/master-data.store';
import { environment } from '@/environments/environment';
import { demoName } from '@/environments/demo-brand';
import { Component, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterModule } from '@angular/router';
import { ToastModule } from 'primeng/toast';
import { FilterService } from 'primeng/api';
import { registerTextOrPhoneFilter } from '@/shared/utils/phone';

@Component({
    selector: 'app-root',
    standalone: true,
    imports: [RouterModule, ToastModule],
    template: `
        <p-toast position="top-center"></p-toast>
        <router-outlet></router-outlet>
        @if (isDemo) {
            <div class="demo-pill" role="status">
                <span class="demo-pill-dot"></span>
                Live demo · Read-only · Data is anonymised
            </div>
        }
    `,
    styles: [
        `
            .demo-pill {
                position: fixed;
                left: 50%;
                bottom: 12px;
                transform: translateX(-50%);
                z-index: 9999;
                display: flex;
                align-items: center;
                gap: 0.5rem;
                padding: 0.4rem 0.9rem;
                border-radius: 999px;
                background: #064e3b;
                color: #ecfdf5;
                font-size: 0.75rem;
                font-weight: 600;
                box-shadow: 0 4px 14px rgba(0, 0, 0, 0.25);
                pointer-events: none;
                white-space: nowrap;
            }
            .demo-pill-dot {
                width: 8px;
                height: 8px;
                border-radius: 50%;
                background: #34d399;
            }
        `
    ]
})
export class AppComponent {
    private store = inject(MasterDataStore);
    private title = inject(Title);

    constructor() {
        // Table searches use this so a phone typed as 01675827778 finds +880 1675-827778.
        registerTextOrPhoneFilter(inject(FilterService));
    }

    isDemo = environment.demo;

    ngOnInit(): void {
        if (this.isDemo) this.title.setTitle(`${demoName} – Live Demo`);
        this.store.loadAll();
    }
}
