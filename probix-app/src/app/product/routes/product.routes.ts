import { Routes } from '@angular/router';

export default [
    {
        path: '',
        loadComponent: () => import('./../components/follow-up-property/follow-up-property').then((c) => c.FollowUpProperty)
    },
    {
        path: 'data-collector',
        loadChildren: () => import('./data-collector.routes'),
        data: { breadcrumb: 'Data Collector' }
    },
    {
        path: 'submissions',
        loadComponent: () => import('./../components/submission-list/submission-list').then((c) => c.SubmissionList),
        data: { breadcrumb: 'Public Submissions' }
    },
    {
        path: 'submission-follow-up',
        loadComponent: () => import('./../components/submission-follow-up/submission-follow-up').then((c) => c.SubmissionFollowUp),
        data: { breadcrumb: 'Owner Follow-up' }
    },
    {
        path: 'onboarding-tasks',
        loadComponent: () => import('./../components/onboarding-tasks/onboarding-tasks').then((c) => c.OnboardingTasks),
        data: { breadcrumb: 'Onboarding Tasks' }
    },
    {
        path: 'inquiries',
        loadComponent: () => import('./../components/inquiry-list/inquiry-list').then((c) => c.InquiryList),
        data: { breadcrumb: 'Property Inquiries' }
    },
    {
        path: 'follow-up',
        loadComponent: () => import('./../components/follow-up-property/follow-up-property').then((c) => c.FollowUpProperty),
        data: { breadcrumb: 'Follow Up' }
    },
    {
        path: 'sold-out',
        loadComponent: () => import('./../components/data-collector/data-collector').then((c) => c.DataCollector),
        data: { breadcrumb: 'Sold Out', type: 'SOLD_OUT' }
    },
    {
        path: 'rejected-listing',
        loadComponent: () => import('./../components/reject-list/reject-list').then((c) => c.RejectList),
        data: { breadcrumb: 'Rejected' }
    }
] as Routes;
