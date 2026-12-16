self.addEventListener('install', function () {
    self.skipWaiting();
});

self.addEventListener('activate', function (event) {
    event.waitUntil(self.clients.claim());
});

// El service worker existe para permitir la instalación como PWA.
// La aplicación requiere conexión con el servidor, por lo que no se cachean respuestas.
self.addEventListener('fetch', function () {
});
