// Lets the CRM be installed on phones and Windows. It does not cache pages:
// the CRM always needs a live connection so everyone sees the same data.
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (e) => e.waitUntil(self.clients.claim()));
self.addEventListener('fetch', () => {});
