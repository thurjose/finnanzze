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

// A push message from the server (D-070). It carries the text ready, in the language of the user.
self.addEventListener('push', (event) => {
  const { title, body, url } = event.data?.json() ?? {}
  event.waitUntil(
    self.registration.showNotification(title ?? 'Finnanzze', {
      body,
      icon: '/icons/icon-192.png',
      data: { url: url ?? '/' },
    }),
  )
})

// A click opens the page of the notice, reusing a window of the app that is already open
self.addEventListener('notificationclick', (event) => {
  event.notification.close()
  const url = new URL(event.notification.data?.url ?? '/', self.location.origin)
  event.waitUntil(
    self.clients
      .matchAll({ type: 'window', includeUncontrolled: true })
      .then((windows) => {
        const open = windows.find(
          (client) => new URL(client.url).origin === url.origin,
        )
        return open
          ? open.navigate(url.href).then((client) => client?.focus())
          : self.clients.openWindow(url.href)
      }),
  )
})
