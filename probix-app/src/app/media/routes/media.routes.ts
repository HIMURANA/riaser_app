import { Routes } from '@angular/router';
import { MediaEditKind } from '@/media/models/media.model';

export default [
    {
        path: 'requests',
        loadComponent: () => import('./../components/request-list/request-list').then((c) => c.RequestList),
        data: { breadcrumb: 'Shoot Requests' }
    },
    {
        path: 'shoots',
        loadComponent: () => import('./../components/shoot-board/shoot-board').then((c) => c.ShootBoard),
        data: { breadcrumb: 'Shoot Schedule' }
    },
    {
        path: 'pi-code',
        loadComponent: () => import('./../components/pi-code-queue/pi-code-queue').then((c) => c.PiCodeQueue),
        data: { breadcrumb: 'PI Code Queue' }
    },
    {
        path: 'editing/photo',
        loadComponent: () => import('./../components/editing-board/editing-board').then((c) => c.EditingBoard),
        data: { breadcrumb: 'Photo Editing', kind: MediaEditKind.Photo }
    },
    {
        path: 'editing/video',
        loadComponent: () => import('./../components/editing-board/editing-board').then((c) => c.EditingBoard),
        data: { breadcrumb: 'Video Editing', kind: MediaEditKind.Video }
    },
    {
        path: 'calendar',
        loadComponent: () => import('./../components/media-calendar/media-calendar').then((c) => c.MediaCalendar),
        data: { breadcrumb: 'Media Calendar' }
    },
    {
        path: 'campaigns',
        loadComponent: () => import('./../components/campaign-list/campaign-list').then((c) => c.CampaignList),
        data: { breadcrumb: 'Ad Campaigns' }
    },
    { path: '', redirectTo: 'requests', pathMatch: 'full' }
] as Routes;
