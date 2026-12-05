import { Routes } from '@angular/router';
import { AppLayout } from '@/layout/components/app.layout';
import { AuthGuard } from '@/core/interceptors/guards/auth.guard';
import { PermissionGuard } from '@/core/interceptors/guards/permission.guard';
import { MasterSettingsComponent } from '@/pages/master/master';

export const appRoutes: Routes = [
    {
        path: '',
        canActivate: [AuthGuard],
        canActivateChild: [PermissionGuard], // menu screens open only with "See" on that screen (Role Permission)
        component: AppLayout,
        children: [
            { path: '', data: { breadcrumb: 'Dashboard' }, loadComponent: () => import('./app/dashboard/dashboard').then((c) => c.Dashboard) },
            { path: 'uikit', data: { breadcrumb: 'UI Kit' }, loadChildren: () => import('./app/pages/uikit/uikit.routes') },
            { path: 'documentation', data: { breadcrumb: 'Documentation' }, loadComponent: () => import('./app/pages/documentation/documentation').then((c) => c.Documentation) },
            { path: 'settings', data: { breadcrumb: 'Settings' }, component: MasterSettingsComponent },
            { path: 'demo-requests', data: { breadcrumb: 'Demo Requests' }, loadComponent: () => import('./app/demo-requests/demo-requests').then((c) => c.DemoRequests) },
            { path: 'holidays', data: { breadcrumb: 'Holiday Management' }, loadComponent: () => import('./app/time-clock/components/holiday-management/holiday-management').then((c) => c.HolidayManagement) },
            { path: 'time-clock-settings', data: { breadcrumb: 'Time Clock Settings' }, loadComponent: () => import('./app/time-clock/components/time-clock-settings/time-clock-settings').then((c) => c.TimeClockSettings) },
            { path: 'product', data: { breadcrumb: 'Product' }, loadChildren: () => import('./app/product/routes/product.routes') },
            { path: 'leave', data: { breadcrumb: 'Leave' }, loadChildren: () => import('./app/leave/leave.route') },
            { path: 'lead', data: { breadcrumb: 'Lead' }, loadChildren: () => import('./app/lead-management/routes/lead.route') },
            { path: 'media', data: { breadcrumb: 'Media & Marketing' }, loadChildren: () => import('./app/media/routes/media.routes') },
            { path: 'apps', data: { breadcrumb: 'Apps' }, loadChildren: () => import('./app/apps/apps.routes') },
            { path: 'ecommerce', loadChildren: () => import('./app/pages/ecommerce/ecommerce.routes') },
            { path: 'profile', data: { breadcrumb: 'Employee Overview' }, loadChildren: () => import('@/user/user.routes') },
            { path: 'reports', data: { breadcrumb: 'Report' }, loadChildren: () => import('./app/report/report.routes') },
            { path: 'attendance', data: { breadcrumb: 'Attendance Sheet' }, loadComponent: () => import('./app/report/components/hr-attendance/hr-attendance').then((c) => c.HrAttendance) },
            { path: 'daily-attendance', data: { breadcrumb: 'Daily Attendance' }, loadComponent: () => import('./app/dashboard/attendance-sheet-widget/attendance-sheet-widget').then((c) => c.AttendanceSheetWidget) },
            { path: 'attendance/:userId', data: { breadcrumb: 'Attendance Detail' }, loadComponent: () => import('./app/time-clock/components/attendance-detail/attendance-detail').then((c) => c.AttendanceDetail) },
            { path: 'attendance-report', data: { breadcrumb: 'Attendance Report' }, loadComponent: () => import('./app/time-clock/components/attendance-report/attendance-report').then((c) => c.AttendanceReport) },
            { path: 'punch-approvals', data: { breadcrumb: 'Punch Approvals' }, loadComponent: () => import('./app/time-clock/components/punch-approvals/punch-approvals').then((c) => c.PunchApprovalsComponent) },
            {
                path: 'blocks',
                data: { breadcrumb: 'Prime Blocks' },
                loadChildren: () => import('@/pages/blocks/blocks.routes')
            },
            { path: 'administrator/permission', data: { breadcrumb: 'Role Permission' }, loadComponent: () => import('./app/administrator/role-permission/role-permission').then((c) => c.RolePermission) },
            { path: 'administrator/role', data: { breadcrumb: 'Roles' }, loadComponent: () => import('./app/administrator/role-management/role-management').then((c) => c.RoleManagement) },
            { path: 'administrator/menu', data: { breadcrumb: 'Menus' }, loadComponent: () => import('./app/administrator/menu-admin/menu-management').then((c) => c.MenuManagement) },
            { path: 'administrator/menu-group', data: { breadcrumb: 'Menu Groups' }, loadComponent: () => import('./app/administrator/menu-admin/menu-group-management').then((c) => c.MenuGroupManagement) },
            {
                path: 'website-management',
                data: { breadcrumb: 'Website Management' },
                loadChildren: () => import('./app/website-management/website-management.routes')
            },
            { path: 'payroll', data: { breadcrumb: 'Payroll' }, loadChildren: () => import('./app/payroll/payroll.route') },
            { path: 'commission', data: { breadcrumb: 'Commission Structure' }, loadChildren: () => import('./app/commission/commission.routes') },
            { path: 'sale', data: { breadcrumb: 'Sale Entry' }, loadChildren: () => import('./app/sale/sale.routes') },
            { path: 'recruitment', data: { breadcrumb: 'Recruitment' }, loadChildren: () => import('./app/recruitment/recruitment.routes') }
        ]
    },
    { path: 'auth', loadChildren: () => import('./app/auth/auth.routes') },
    { path: 'landing', loadComponent: () => import('./app/pages/landing/landing').then((c) => c.Landing) },
    { path: 'notfound', loadComponent: () => import('./app/pages/notfound/notfound').then((c) => c.Notfound) },
    { path: '**', redirectTo: '/notfound' }
];
