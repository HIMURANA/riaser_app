import { Component, ElementRef, inject, ViewChild } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { environment } from '@/environments/environment';
import { CommonModule } from '@angular/common';
import { StyleClassModule } from 'primeng/styleclass';
import { LayoutService } from '@/layout/service/layout.service';
import { InputText } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { FormsModule } from '@angular/forms';
import { AppSidebar } from './app.sidebar';
import { PopoverModule } from 'primeng/popover';
import { AvatarModule } from 'primeng/avatar';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { UserRoleStore } from '@/store/user/user-role.store';
import { LocalStorageService } from 'ngx-webstorage';
import { NotificationBell } from '@/shared/components/notification-bell/notification-bell';

@Component({
    selector: '[app-topbar]',
    standalone: true,
    imports: [RouterModule, CommonModule, StyleClassModule, FormsModule, AppSidebar, InputText, ButtonModule, IconField, InputIcon, CardModule, TagModule, AvatarModule, PopoverModule, ButtonModule, NotificationBell],
    template: `
        <div class="topbar-start">
            <button pButton #menubutton type="button" class="topbar-menubutton p-trigger duration-300" (click)="onMenuButtonClick()">
                <i class="pi pi-bars"></i>
            </button>
        </div>
        <div class="layout-topbar-menu-section">
            <div app-sidebar></div>
        </div>
        <div class="topbar-end">
            <p-popover #op>
                <ng-template #content>
                    <!-- Profile Header -->
                    <div style="background: linear-gradient(135deg, #10b981 0%, #059669 100%); margin: -0.5rem -0.5rem 0; padding: 1.5rem 1.25rem 1rem; border-radius: 8px 8px 0 0; text-align: center;">
                        <!-- Avatar with fallback -->
                        <div
                            style="width: 64px; height: 64px; border-radius: 50%; border: 3px solid rgba(255,255,255,0.5); margin: 0 auto 0.6rem; overflow: hidden; background: rgba(255,255,255,0.2); display: flex; align-items: center; justify-content: center;"
                        >
                            <img *ngIf="avatarUrl() !== 'https://app.hazira.com/content/images/person.svg'" [src]="avatarUrl()" style="width:100%;height:100%;object-fit:cover;border-radius:50%;" alt="Avatar" />
                            <span *ngIf="avatarUrl() === 'https://app.hazira.com/content/images/person.svg'" style="font-size: 1.6rem; font-weight: 700; color: #fff;">{{ (userRoleStore.user()?.name ?? 'U')[0].toUpperCase() }}</span>
                        </div>
                        <div style="color: #fff; font-weight: 700; font-size: 1rem; margin-bottom: 0.2rem;">{{ userRoleStore.user()?.name }}</div>
                        <div style="color: rgba(255,255,255,0.8); font-size: 0.75rem;">{{ userRoleStore.roles()[0]?.role?.name }} · {{ userRoleStore.roles()[0]?.branch?.name }}</div>
                    </div>

                    <!-- Contact Info -->
                    <div style="padding: 0.75rem 1rem; border-bottom: 1px solid #f3f4f6;">
                        <div style="display: flex; align-items: center; gap: 0.5rem; font-size: 0.8rem; color: #6b7280; margin-bottom: 0.4rem;">
                            <i class="pi pi-envelope" style="color: #10b981; font-size: 0.75rem;"></i>
                            <span>{{ userRoleStore.user()?.email }}</span>
                        </div>
                        <div style="display: flex; align-items: center; gap: 0.5rem; font-size: 0.8rem; color: #6b7280;">
                            <i class="pi pi-phone" style="color: #10b981; font-size: 0.75rem;"></i>
                            <span>{{ userRoleStore.user()?.phone }}</span>
                        </div>
                    </div>

                    <!-- Actions -->
                    <div class="flex flex-column gap-2 py-2 px-2">
                        <p-button variant="text" icon="pi pi-user" size="small" label="My Profile" severity="info" class="w-full" routerLink="/profile/me" (onClick)="op.hide()" />
                        <p-button variant="outlined" (click)="logout()" icon="pi pi-sign-out" size="small" label="Logout" severity="danger" class="w-full" />
                    </div>
                </ng-template>
            </p-popover>

            <div class="flex justify-end p-4 align-items-center gap-2">
                <app-notification-bell></app-notification-bell>
                <!-- Initials fallback when no avatar -->
                <div
                    *ngIf="avatarUrl() === 'https://app.hazira.com/content/images/person.svg'"
                    (click)="op.toggle($event)"
                    class="cursor-pointer"
                    style="width: 48px; height: 48px; border-radius: 50%; background: linear-gradient(135deg, #10b981, #059669); display: flex; align-items: center; justify-content: center; color: white; font-weight: 700; font-size: 1.1rem; border: 2px solid #e5e7eb;"
                >
                    {{ (userRoleStore.user()?.name ?? 'U')[0].toUpperCase() }}
                </div>
                <p-avatar *ngIf="avatarUrl() !== 'https://app.hazira.com/content/images/person.svg'" (click)="op.toggle($event)" [image]="avatarUrl()" class="mr-2 cursor-pointer" size="large" shape="circle" />
            </div>
            <!-- <ul class="topbar-menu">
                <li [class]="layoutService.isHorizontal() ? 'topbar-search hidden' : 'topbar-search hidden sm:block'">
                    <p-iconfield>
                        <p-inputicon class="pi pi-search" />
                        <input pInputText type="text" placeholder="Search" class="w-48 sm:w-full" />
                    </p-iconfield>
                </li>
                <li [class]="layoutService.isHorizontal() ? 'block topbar-item' : 'block sm:!hidden topbar-item'">
                    <a pStyleClass="@next" enterFromClass="!hidden" enterActiveClass="animate-scalein" leaveToClass="!hidden" leaveActiveClass="animate-fadeout" [hideOnOutsideClick]="true">
                        <p-button type="button" icon="pi pi-search" text severity="secondary"></p-button>
                    </a>
                    <ul class="!hidden topbar-menu active-topbar-menu !p-4 w-60 z-5">
                        <p-iconfield class="w-full">
                            <p-inputicon class="pi pi-search" />
                            <input pInputText type="text" placeholder="Search" class="w-full" />
                        </p-iconfield>
                    </ul>
                </li>
                <li class="topbar-item">
                    <a pStyleClass="@next" enterFromClass="!hidden" enterActiveClass="animate-scalein" leaveToClass="!hidden" leaveActiveClass="animate-fadeout" [hideOnOutsideClick]="true" class="cursor-pointer">
                        <img class="rounded-xl w-8 h-8" src="/images/avatar-m-1.jpg" alt="Profile" />
                    </a>
                    <ul [class]="'topbar-menu active-topbar-menu !p-6 w-60 z-50 !hidden'">
                        <li role="menuitem" class="!m-0 !mb-4">
                            <a
                                (click)="onTopbarItemClick()"
                                class="cursor-pointer flex items-center hover:text-primary-500 duration-200"
                                pStyleClass="@grandparent"
                                enterFromClass="!hidden"
                                enterActiveClass="animate-scalein"
                                leaveToClass="!hidden"
                                leaveActiveClass="animate-fadeout"
                                [hideOnOutsideClick]="true"
                            >
                                <i class="pi pi-fw pi-lock mr-2"></i>
                                <span>Privacy</span>
                            </a>
                        </li>
                        <li role="menuitem" class="!m-0 !mb-4">
                            <a
                                (click)="onTopbarItemClick()"
                                class="cursor-pointer flex items-center hover:text-primary-500 duration-200"
                                pStyleClass="@grandparent"
                                enterFromClass="!hidden"
                                enterActiveClass="animate-scalein"
                                leaveToClass="!hidden"
                                leaveActiveClass="animate-fadeout"
                                [hideOnOutsideClick]="true"
                            >
                                <i class="pi pi-fw pi-cog mr-2"></i>
                                <span>Settings</span>
                            </a>
                        </li>
                        <li role="menuitem" class="!m-0">
                            <a
                                (click)="onTopbarItemClick()"
                                class="cursor-pointer flex items-center hover:text-primary-500 duration-200"
                                pStyleClass="@grandparent"
                                enterFromClass="!hidden"
                                enterActiveClass="animate-scalein"
                                leaveToClass="!hidden"
                                leaveActiveClass="animate-fadeout"
                                [hideOnOutsideClick]="true"
                            >
                                <i class="pi pi-fw pi-sign-out mr-2"></i>
                                <span>Logout</span>
                            </a>
                        </li>
                    </ul>
                </li>

                
                <li>
                    <button pButton type="button" icon="pi pi-cog" class="flex-shrink-0 !rounded-xl !w-8 !h-8" (click)="onConfigButtonClick()"></button>
                </li>
                <li>
                    <button pButton type="button" icon="pi pi-arrow-left" class="flex-shrink-0" text severity="secondary" (click)="onRightMenuButtonClick()"></button>
                </li>
            </ul> -->
        </div>
    `,
    host: {
        class: 'layout-topbar'
    }
})
export class AppTopbar {
    layoutService = inject(LayoutService);
    userRoleStore = inject(UserRoleStore);

    el = inject(ElementRef);

    @ViewChild('menubutton') menuButton!: ElementRef;

    @ViewChild(AppSidebar) appSidebar!: AppSidebar;

    constructor(
        private localStorageService: LocalStorageService,
        private router: Router
    ) {
        this.userRoleStore.load(); // Load from localStorage or API
    }

    avatarUrl() {
        const u = this.userRoleStore.user();
        if (u && u.imgUrl) {
            if (u.imgUrl.startsWith('http')) return u.imgUrl;
            return `${environment.apiBaseUrl.replace('/api', '')}/uploads/${u.imgUrl}`;
        }
        return 'https://app.hazira.com/content/images/person.svg';
    }

    logout() {
        // Clear local storage
        this.localStorageService.clear();

        if (environment.demo) {
            this.router.navigate(['/auth/demo'], { queryParams: { ended: 1 } });
            return;
        }

        // Redirect to login page
        this.router.navigate(['/auth/login']);
    }

    onMenuButtonClick() {
        this.layoutService.onMenuToggle();
    }

    onConfigButtonClick() {
        this.layoutService.toggleConfigSidebar();
    }

    onRightMenuButtonClick() {
        this.layoutService.showRightMenu();
    }

    onTopbarItemClick() {
        document.body.click();
    }
}
