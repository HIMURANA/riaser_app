import { Routes } from '@angular/router';

export default [
    {
        path: '',
        loadComponent: () => import('./components/commission-rule-list/commission-rule-list').then((c) => c.CommissionRuleList),
        data: { breadcrumb: 'Commission Structure' }
    },
    {
        path: 'sales-count-tiers',
        loadComponent: () => import('./components/sales-count-tier-list/sales-count-tier-list').then((c) => c.SalesCountTierList),
        data: { breadcrumb: 'Sales Count Tiers' }
    },
    {
        path: 'land-profit-bonus-tiers',
        loadComponent: () => import('./components/land-profit-bonus-tier-list/land-profit-bonus-tier-list').then((c) => c.LandProfitBonusTierList),
        data: { breadcrumb: 'Land Profit Bonus Tiers' }
    },
    {
        path: 'monthly-targets',
        loadComponent: () => import('./components/monthly-target-list/monthly-target-list').then((c) => c.MonthlyTargetList),
        data: { breadcrumb: 'Monthly Targets' }
    },
    {
        path: 'quarterly-achievement',
        loadComponent: () => import('./components/quarterly-achievement/quarterly-achievement').then((c) => c.QuarterlyAchievement),
        data: { breadcrumb: 'Quarterly Achievement' }
    }
] as Routes;
