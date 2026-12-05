import { Routes } from '@angular/router';

export default [
    { path: '', redirectTo: 'job-circulars', pathMatch: 'full' },
    {
        path: 'job-circulars',
        data: { breadcrumb: 'Job Circulars' },
        loadComponent: () => import('./components/job-circular-list/job-circular-list').then((c) => c.JobCircularList)
    },
    {
        path: 'job-circulars/new',
        data: { breadcrumb: 'New Circular' },
        loadComponent: () => import('./components/job-circular-form/job-circular-form').then((c) => c.JobCircularForm)
    },
    {
        path: 'job-circulars/:id/edit',
        data: { breadcrumb: 'Edit Circular' },
        loadComponent: () => import('./components/job-circular-form/job-circular-form').then((c) => c.JobCircularForm)
    },
    {
        path: 'job-circulars/:id',
        data: { breadcrumb: 'Circular Details' },
        loadComponent: () => import('./components/job-circular-detail/job-circular-detail').then((c) => c.JobCircularDetail)
    },
    {
        path: 'pipeline',
        data: { breadcrumb: 'Hiring Pipeline' },
        loadComponent: () => import('./components/pipeline-board/pipeline-board').then((c) => c.PipelineBoard)
    },
    {
        path: 'schedule',
        data: { breadcrumb: 'Interview Schedule' },
        loadComponent: () => import('./components/interview-schedule/interview-schedule').then((c) => c.InterviewSchedule)
    },
    {
        path: 'whatsapp-templates',
        data: { breadcrumb: 'WhatsApp Templates' },
        loadComponent: () => import('./components/whatsapp-templates/whatsapp-templates').then((c) => c.WhatsappTemplates)
    },
    {
        path: 'offers',
        data: { breadcrumb: 'Offer Letters' },
        loadComponent: () => import('./components/offers/offers').then((c) => c.Offers)
    },
    {
        path: 'offers/new',
        data: { breadcrumb: 'New Letter' },
        loadComponent: () => import('./components/letter-form/letter-form').then((c) => c.LetterForm)
    },
    {
        path: 'offers/:id/edit',
        data: { breadcrumb: 'Edit Letter' },
        loadComponent: () => import('./components/letter-form/letter-form').then((c) => c.LetterForm)
    },
    {
        path: 'offers/:id',
        data: { breadcrumb: 'Letter' },
        loadComponent: () => import('./components/letter-detail/letter-detail').then((c) => c.LetterDetail)
    },
    {
        path: 'email-intake',
        data: { breadcrumb: 'Email Applications' },
        loadComponent: () => import('./components/email-intake/email-intake').then((c) => c.EmailIntake)
    },
    {
        path: 'candidates',
        data: { breadcrumb: 'Candidates' },
        loadComponent: () => import('./components/candidate-list/candidate-list').then((c) => c.CandidateList)
    },
    {
        path: 'candidates/new',
        data: { breadcrumb: 'Add Candidate' },
        loadComponent: () => import('./components/candidate-form/candidate-form').then((c) => c.CandidateForm)
    },
    {
        path: 'candidates/:id/edit',
        data: { breadcrumb: 'Edit Candidate' },
        loadComponent: () => import('./components/candidate-form/candidate-form').then((c) => c.CandidateForm)
    },
    {
        path: 'candidates/:id',
        data: { breadcrumb: 'Candidate Details' },
        loadComponent: () => import('./components/candidate-detail/candidate-detail').then((c) => c.CandidateDetail)
    }
] as Routes;
