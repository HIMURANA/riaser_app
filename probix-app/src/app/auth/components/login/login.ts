import { AppConfigurator } from '@/layout/components/app.configurator';
import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';

import { ButtonModule } from 'primeng/button';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';

import { MessageService } from 'primeng/api';

import { AuthService } from '../../services/auth.service';
import { LoginRequest } from '../../auth.model';
import { UserRoleStore } from '@/store/user/user-role.store';
import { catchError, finalize, of, switchMap, tap } from 'rxjs';
import { Password } from 'primeng/password';
import { MenuStore } from '@/store/user/menu.store';
import { UsersStore } from '@/store/user/users.store';

@Component({
    selector: 'app-login',
    imports: [CommonModule, FormsModule, ButtonModule, InputTextModule, RouterModule, InputIcon, IconField, MessageModule, Password, AppConfigurator],
    templateUrl: './login.html',
    styleUrl: './login.scss'
})
export class Login {
    userRoleStore = inject(UserRoleStore);
    menuStore = inject(MenuStore);
    usersStore = inject(UsersStore);

    submit = false;
    isLoading = false;

    emailOrPhone: string | null = null;
    password: string | null = null;
    checked: boolean = true;

    constructor(
        private router: Router,
        private messageService: MessageService,
        private authService: AuthService
    ) {}

    login() {
        this.submit = true;

        if (!this.emailOrPhone || !this.password) return;

        const payload: LoginRequest = {
            phoneOrEmail: this.emailOrPhone,
            password: this.password
        };

        this.isLoading = true;

        this.authService
            .login(payload)
            .pipe(
                tap(() => {
                    this.submit = true; // Redundant since already set, but kept as you had it
                }),

                switchMap((response) => {
                    if (!response.success) {
                        this.messageService.add({
                            severity: 'error',
                            summary: 'Error',
                            detail: response.message || 'Login failed.'
                        });
                        // Throw to jump to catchError
                        throw new Error('Login failed');
                    }

                    // Save token
                    this.authService.authenticateSuccess(response.token!, this.checked);

                    const roles = response?.userRoles?.roles || [];

                    if (roles.length === 1) {
                        const selected = {
                            user_id: String(roles[0].userId),
                            role_id: String(roles[0].roleId)
                        };

                        // Select the only role and navigate after success
                        return this.authService.selectRole(selected).pipe(
                            tap((newResponse) => {
                                if (newResponse.success && newResponse?.data?.token) {
                                    this.menuStore.set(newResponse?.data?.menus);
                                    this.userRoleStore.set(response.userRoles);
                                    this.authService.authenticateSuccess(newResponse.data.token, this.checked);
                                    this.usersStore.load();

                                    this.router.navigate(['/']);
                                } else {
                                    // Handle missing token from selectRole response
                                    this.messageService.add({
                                        severity: 'error',
                                        summary: 'Error',
                                        detail: newResponse.message || 'Role selection failed: no token received.'
                                    });
                                }
                            })
                        );
                    }

                    // Multiple roles: store and navigate to roles page
                    this.userRoleStore.set(response.userRoles);
                    this.router.navigate(['/auth/roles']);

                    // Return observable to complete pipeline
                    return of(null);
                }),

                catchError((err) => {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: err?.error?.message || err?.message || 'Something went wrong.'
                    });
                    return of(null);
                }),

                finalize(() => {
                    this.submit = false;
                    this.isLoading = false;
                })
            )
            .subscribe();
    }
}
