import { Component, computed, ElementRef, inject, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AppMenuitem } from '@/layout/components/app.menuitem';
import { MenuStore } from '@/store/user/menu.store';

interface MenuItem {
    label?: string;
    icon?: string;
    routerLink?: string[];
    url?: string[];
    target?: '_blank' | '_self' | '_parent' | '_top';
    routerLinkActiveOptions?: { [key: string]: any };
    items?: MenuItem[];
    separator?: boolean;
    visible?: boolean;
    disabled?: boolean;
    command?: (event?: any) => void;
    class?: string;
    style?: string;
    styleClass?: string;
    id?: string;
    urlTarget?: '_blank' | '_self' | '_parent' | '_top';
}

@Component({
    selector: '[app-menu]',
    standalone: true,
    imports: [CommonModule, AppMenuitem, RouterModule],
    template: ` <ul class="layout-menu" #menuContainer>
        <ng-container *ngFor="let item of model(); let i = index">
            <li app-menuitem *ngIf="!item.separator" [item]="item" [index]="i" [root]="true"></li>
            <li *ngIf="item.separator" class="menu-separator"></li>
        </ng-container>
    </ul>`,
    host: {
        class: 'layout-menu-container'
    }
})
export class AppMenu {
    menuStore = inject(MenuStore);
    el: ElementRef = inject(ElementRef);

    /**
     * Sidebar model. A group lists its screens; screens with a parent_id sit inside that folder (a menu row without a route), to any depth,
     * so the Website group can show: header menu > content group > screens.
     */
    model = computed<MenuItem[]>(() =>
        (this.menuStore.menus() || []).map((g) => {
            const all = (g.menus ?? []).filter((x) => x.is_menu == true);
            const ids = new Set(all.map((x) => x.Id));
            const build = (parent: number): MenuItem[] =>
                all
                    .filter((x) => (x.parent_id && ids.has(x.parent_id) ? x.parent_id : 0) === parent)
                    .sort((p, q) => p.serial - q.serial)
                    .map((x) => {
                        const kids = build(x.Id);
                        return { label: x.label, icon: x.icon, routerLink: kids.length || !x.router_link ? undefined : [x.router_link], items: kids.length ? kids : undefined };
                    });
            return { label: g.label, icon: g.icon, items: build(0) };
        })
            // Groups with no screen (e.g. "Access Rules": permission-only keys) are not shown in the sidebar.
            .filter((g) => (g.items?.length ?? 0) > 0)
    );

    @ViewChild('menuContainer') menuContainer!: ElementRef;

    ngOnInit() {
        this.menuStore.load(); // <--- You MUST call this
        this.menuStore.loadRolePools(); // user pools per role, for assignee / team pickers
    }
}
