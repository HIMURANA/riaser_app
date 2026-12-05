// Post-build step for the demo build: the shared index.html references a few assets with root-absolute paths
// (/layout, /images). Under the demo domain the app lives in /demo-app/, so re-point them there.
// usage: node scripts/patch-demo-index.mjs [crm] [path/to/index.html]
import { readFileSync, writeFileSync } from 'node:fs';

const crm = process.argv[2] === 'crm';
const file = process.argv[3] ?? (crm ? 'dist/demo-crm-app/browser/index.html' : 'dist/demo-app/browser/index.html');
let html = readFileSync(file, 'utf8');
html = html.replace(/(href|src)="\/(layout|images)\//g, '$1="/demo-app/$2/').replace('<title>ProBix</title>', crm ? '<title>Leonis CRM – Live Demo</title>' : '<title>Leonis HR – Live Demo</title>');
writeFileSync(file, html);
console.log('patched', file);
