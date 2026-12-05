import { Routes } from '@angular/router';
import { AccessDenied } from '../pages/auth/accessdenied';
import { Error } from '../pages/auth/error';
import { ForgotPassword } from '../pages/auth/forgotpassword';
import { NewPassword } from '../pages/auth/newpassword';
import { Verification } from '../pages/auth/verification';
import { LockScreenComponent } from '../pages/auth/lockscreen';
import { Login } from './components/login/login';
import { UserRole } from './components/user-role/user-role';
import { AuthGuard } from '@/core/interceptors/guards/auth.guard';
import { Register } from './components/register/register';
import { DemoEntry } from './components/demo-entry/demo-entry';

export default [
    { path: 'error', component: Error },
    { path: 'access', component: AccessDenied },
    { path: 'login', component: Login },
    { path: 'demo', component: DemoEntry },
    {
        path: 'roles',
        canActivate: [AuthGuard],
        component: UserRole
    },
    { path: 'forgotpassword', component: ForgotPassword },
    { path: 'register', component: Register },
    { path: 'newpassword', component: NewPassword },
    { path: 'verification', component: Verification },
    { path: 'lockscreen', component: LockScreenComponent },
    { path: '**', redirectTo: '/notfound' }
] as Routes;
