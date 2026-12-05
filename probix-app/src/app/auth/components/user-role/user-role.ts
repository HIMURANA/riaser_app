import { IUserRole, UserRoles } from '@/auth/auth.model';
import { UserRoleStore } from '@/store/user/user-role.store';
import { Component, inject, OnInit } from '@angular/core';
import { AvatarModule } from 'primeng/avatar';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { PopoverModule } from 'primeng/popover';
import { TagModule } from 'primeng/tag';

@Component({
    selector: 'app-user-role',
    imports: [CardModule, TagModule, AvatarModule, PopoverModule, ButtonModule],
    templateUrl: './user-role.html',
    styleUrl: './user-role.scss'
})
export class UserRole {
    userRoleStore = inject(UserRoleStore);
    selectedRole?: IUserRole;

    constructor() {
        this.userRoleStore.load();
    }

    selectRole(role: any) {
        this.selectedRole = role;
    }
}
