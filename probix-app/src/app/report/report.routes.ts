import { Routes } from '@angular/router';

export default [
    { path: 'sales', data: { breadcrumb: 'Sales Report' }, loadComponent: () => import('./components/sales-report/sales-report').then((c) => c.SalesReport) },
    { path: 'daily-activity', data: { breadcrumb: 'Daily Activity Report' }, loadComponent: () => import('./components/daily-activity-report/daily-activity-report').then((c) => c.DailyActivityReport) },
    { path: 'hr-attendance', data: { breadcrumb: 'HR Attendance' }, loadComponent: () => import('./components/hr-attendance/hr-attendance').then((c) => c.HrAttendance) },
    { path: 'leads', data: { breadcrumb: 'Lead Report' }, loadComponent: () => import('./components/lead-report/lead-report').then((c) => c.LeadReport) },
    { path: 'products', data: { breadcrumb: 'Product Report' }, loadComponent: () => import('./components/product-report/product-report').then((c) => c.ProductReport) },
    { path: 'marketing', data: { breadcrumb: 'Marketing Report' }, loadComponent: () => import('./components/marketing-report/marketing-report').then((c) => c.MarketingReport) },
    { path: 'owners', data: { breadcrumb: 'Owner Report' }, loadComponent: () => import('./components/owner-report/owner-report').then((c) => c.OwnerReport) },
    { path: 'management', data: { breadcrumb: 'Management Report' }, loadComponent: () => import('./components/management-report/management-report').then((c) => c.ManagementReport) },
    { path: 'lead-sla', data: { breadcrumb: 'Lead Follow-up Report' }, loadComponent: () => import('./components/lead-sla-report/lead-sla-report').then((c) => c.LeadSlaReport) }
] as Routes;
