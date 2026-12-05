import { Routes } from '@angular/router';

export default [
    {
        path: '',
        loadComponent: () => import('./../components/data-collector/data-collector').then((c) => c.DataCollector)
        // data: { breadcrumb: 'List' }
    },
    {
        path: 'add',
        loadComponent: () => import('./../components/add-property/add-edit-property-basic').then((c) => c.AddEditPropertyBasic),
        data: { breadcrumb: 'Add' }
    },
    {
        path: 'edit/:id',
        loadComponent: () => import('./../components/add-property/add-edit-property-basic').then((c) => c.AddEditPropertyBasic),
        data: { breadcrumb: 'Edit' }
    }
] as Routes;
