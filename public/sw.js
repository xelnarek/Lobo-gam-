const CACHE_VERSION = 'lobo-static-v1';
const BASE_PATH = new URL('.', self.location.href).pathname.replace(/\/$/, '');
const STATIC_ASSETS = [`${BASE_PATH}/manifest.json`];

const NEVER_CACHE_HOSTS = [
  'firestore.googleapis.com',
  'identitytoolkit.googleapis.com',
  'securetoken.googleapis.com',
];

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(CACHE_VERSION).then((cache) => cache.addAll(STATIC_ASSETS).catch(() => undefined))
  );
  self.skipWaiting();
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys().then((keys) =>
      Promise.all(
        keys
          .filter((key) => key !== CACHE_VERSION)
          .map((key) => caches.delete(key))
      )
    )
  );
  self.clients.claim();
});

function shouldBypass(request) {
  if (request.method !== 'GET') return true;
  let url;
  try {
    url = new URL(request.url);
  } catch {
    return true;
  }
  if (url.pathname.startsWith('/api/')) return true;
  if (NEVER_CACHE_HOSTS.some((host) => url.hostname.includes(host))) return true;
  return false;
}

function isCacheFirstPath(pathname) {
  return (
    pathname.startsWith(`${BASE_PATH}/themes/`) ||
    pathname === `${BASE_PATH}/manifest.json` ||
    pathname === `${BASE_PATH}/icon` ||
    pathname === `${BASE_PATH}/apple-icon` ||
    pathname.endsWith('.png') ||
    pathname.endsWith('.jpg') ||
    pathname.endsWith('.svg') ||
    pathname.endsWith('.ico')
  );
}

self.addEventListener('fetch', (event) => {
  const { request } = event;
  if (shouldBypass(request)) return;

  const url = new URL(request.url);
  if (url.origin !== self.location.origin) return;

  if (request.mode === 'navigate') {
    event.respondWith(
      fetch(request)
        .then((response) => {
          if (response && response.ok) {
            const copy = response.clone();
            caches.open(CACHE_VERSION).then((cache) => cache.put(request, copy)).catch(() => undefined);
          }
          return response;
        })
        .catch(() =>
          caches.match(request).then((cached) => cached || caches.match(`${BASE_PATH}/`))
        )
    );
    return;
  }

  if (isCacheFirstPath(url.pathname)) {
    event.respondWith(
      caches.match(request).then((cached) => {
        if (cached) return cached;
        return fetch(request).then((response) => {
          if (response && response.ok) {
            const copy = response.clone();
            caches.open(CACHE_VERSION).then((cache) => cache.put(request, copy)).catch(() => undefined);
          }
          return response;
        });
      })
    );
  }
});
