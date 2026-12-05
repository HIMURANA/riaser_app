import { Routes } from '@angular/router';

export default [
    {
        path: '',
        loadComponent: () => import('./components/sale-list/sale-list').then((c) => c.SaleList),
        data: { breadcrumb: 'Sale Entry' }
    }
] as Routes;
