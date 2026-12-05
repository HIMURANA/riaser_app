import { Routes } from '@angular/router';

export default [
    {
        path: '',
        loadComponent: () => import('./components/leave-overview/leave-overview').then((c) => c.LeaveOverview)
    },
    {
        path: 'type',
        loadComponent: () => import('./components/leave-type/leave-type').then((c) => c.LeaveType),
        data: { breadcrumb: 'Leave Type' }
    }
    // {
    //     path: 'follow-up',
    //     loadComponent: () => import('./../components/follow-up-property/follow-up-property').then((c) => c.FollowUpProperty),
    //     data: { breadcrumb: 'Follow Up' }
    // },
    // {
    //     path: 'sold-out',
    //     loadComponent: () => import('./../components/data-collector/data-collector').then((c) => c.DataCollector),
    //     data: { breadcrumb: 'Sold Out', type : 'SOLD_OUT'}
    // },
    // {
    //     path: 'rejected-listing',
    //     loadComponent: () => import('./../components/reject-list/reject-list').then((c) => c.RejectList),
    //     data: { breadcrumb: 'Rejected' }
    // },
] as Routes;
