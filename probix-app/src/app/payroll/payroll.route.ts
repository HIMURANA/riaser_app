import { Routes } from '@angular/router';

export default [
    {
        path: '',
        loadComponent: () => import('./components/generate-payroll/generate-payroll').then((c) => c.GeneratePayroll)
    },
    {
        path: 'pay-head-types',
        loadComponent: () => import('./components/pay-head-type-list/pay-head-type-list').then((c) => c.PayHeadTypeList),
        data: { breadcrumb: 'Salary Components' }
    },
    {
        path: 'salary-structure',
        loadComponent: () => import('./components/salary-structure-setup/salary-structure-setup').then((c) => c.SalaryStructureSetup),
        data: { breadcrumb: 'Salary Structure' }
    },
    {
        path: 'adjustments',
        loadComponent: () => import('./components/payroll-adjustment-list/payroll-adjustment-list').then((c) => c.PayrollAdjustmentList),
        data: { breadcrumb: 'Payroll Adjustments' }
    }
] as Routes;
