// environment.local.ts — `ng serve --build-target freya-ng:build:local`: the API running on this machine (dotnet run, port 5189).
// Keep the same keys as environment.ts: the app reads all of them.
export const environment = {
    production: false,
    demo: false,
    mediaUrl: 'http://localhost:5189/uploads',
    apiBaseUrl: 'http://localhost:5189/api',
    siteUrl: 'http://localhost:3002'
};
