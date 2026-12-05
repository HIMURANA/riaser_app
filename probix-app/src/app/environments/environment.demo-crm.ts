// environment.demo-crm.ts - read-only CRM demo embedded in the Leonis CRM landing page (same origin as the landing site).
// /demo-api is an IIS child application (the ProBix demo API, Demo:Product=crm) on the same site, so no proxy and no CORS are needed.
export const environment = {
    production: true,
    demo: true,
    demoName: 'Leonis CRM',
    mediaUrl: '/demo-api/uploads',
    apiBaseUrl: '/demo-api/api',
    siteUrl: 'https://propertyindexbd.com'
};
