import { Routes } from '@angular/router';
import { EmployeeCreate } from './components/employee-create/employee-create';
import { UserList } from './components/user-list/user-list';
import { ProfileComponent } from './components/profile/profile';

export default [
    { path: '', redirectTo: 'list', pathMatch: 'full' },
    { path: 'list', data: { breadcrumb: 'List' }, component: UserList },
    { path: 'create', data: { breadcrumb: 'Create' }, component: EmployeeCreate },
    { path: 'me', data: { breadcrumb: 'My Profile' }, component: ProfileComponent },
    { path: ':userId', data: { breadcrumb: 'Employee Profile' }, component: ProfileComponent }
] as Routes;
