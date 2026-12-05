// environment.demo.ts - read-only HR demo embedded in the Leonis HR landing page (same origin as the landing site).
// /demo-api is proxied by Netlify to the ProBix API (see leonis-hr/netlify.toml).
export const environment = {
    production: true,
    demo: true,
    mediaUrl: '/demo-api/uploads',
    apiBaseUrl: '/demo-api',
    siteUrl: 'https://propertyindexbd.com'
};
