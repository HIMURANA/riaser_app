// environment.ts
export const environment = {
    production: false,
    demo: false,
    //mediaUrl: 'http://192.168.1.136:5189/uploads',
    //apiBaseUrl: 'http://192.168.1.136:5189/api',
    mediaUrl: 'https://propertyindexbd.com:8088/uploads',
    apiBaseUrl: 'https://propertyindexbd.com:8088/api',
    //mediaUrl: 'http://localhost:5189/uploads',
    //apiBaseUrl: 'http://localhost:5189/api',
    // Public website the "View on site" links open: the local site while the admin runs on localhost, the live site everywhere else.
    // (Production builds reuse this file, so this must not be a fixed localhost address.)
    siteUrl: typeof window !== 'undefined' && ['localhost', '127.0.0.1'].includes(window.location.hostname) ? 'http://localhost:3002' : 'https://propertyindexbd.com'
};
