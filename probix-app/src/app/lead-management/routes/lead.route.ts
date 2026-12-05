import { Routes } from '@angular/router';
import { LeadRoutingResolveService } from '../services/lead-routing-resolve.service';

export default [
    {
        path: '',
        loadComponent: () => import('./../components/manage-leads/manage-leads').then((c) => c.ManageLeads),
        data: { breadcrumb: 'List', type: 'LIST' }
    },
    {
        path: 'add',
        loadComponent: () => import('./../components/add-lead/add-lead').then((c) => c.AddLead),
        data: { breadcrumb: 'Add' }
    },
    {
        path: 'edit/:id',
        loadComponent: () => import('./../components/add-lead/add-lead').then((c) => c.AddLead),
        resolve: {
            data: LeadRoutingResolveService
        },
        data: { breadcrumb: 'Edit' }
    },
    {
        path: 'junk',
        loadComponent: () => import('./../components/manage-leads/manage-leads').then((c) => c.ManageLeads),
        data: { breadcrumb: 'Junk', type: 'JUNK' }
    },
    {
        path: 'junk-requests',
        loadComponent: () => import('./../components/junk-requests/junk-requests').then((c) => c.JunkRequests),
        data: { breadcrumb: 'Junk Requests' }
    },
    {
        path: 'queries',
        loadComponent: () => import('./../components/ad-query-list/ad-query-list').then((c) => c.AdQueryList),
        data: { breadcrumb: 'Form Queries' }
    },
    {
        path: 'registrations',
        loadComponent: () => import('./../components/lead-registrations/lead-registrations').then((c) => c.LeadRegistrations),
        data: { breadcrumb: 'Registered Products' }
    },
    {
        path: 'whatsapp-inbox',
        loadComponent: () => import('./../components/whatsapp-inbox/whatsapp-inbox').then((c) => c.WhatsAppInbox),
        data: { breadcrumb: 'WhatsApp Inbox' }
    },
    {
        path: 'follow-up',
        loadComponent: () => import('./../components/lead-follow-up/lead-follow-up').then((c) => c.LeadFollowUp),
        data: { breadcrumb: 'Follow Up' }
    }
] as Routes;
