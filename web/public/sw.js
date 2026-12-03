// Keeps only the files of the app on the device. Financial data (/api) is never cached.
const cacheName = 'finnanzze-v1'
const offlinePage = '/offline.html'

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(cacheName).then((cache) => cache.add(offlinePage)),
  )
})

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches
      .keys()
      .then((names) =>
        Promise.all(
          names
            .filter((name) => name !== cacheName)
            .map((name) => caches.delete(name)),
        ),
      ),
  )
})

self.addEventListener('fetch', (event) => {
  const { request } = event
  const url = new URL(request.url)

  if (request.method !== 'GET' || url.origin !== self.location.origin) {
    return
  }

  if (request.mode === 'navigate') {
    // The page always comes from the server, so a new version appears at once
    event.respondWith(fetch(request).catch(() => caches.match(offlinePage)))
  } else if (url.pathname.startsWith('/assets/')) {
    // The name of these files changes with their content, so a copy never gets old
    event.respondWith(fromCacheFirst(request))
  }
})

async function fromCacheFirst(request) {
  const cache = await caches.open(cacheName)
  const cached = await cache.match(request)
  if (cached) {
    return cached
  }

  const response = await fetch(request)
  if (response.ok) {
    await cache.put(request, response.clone())
  }
  return response
}
