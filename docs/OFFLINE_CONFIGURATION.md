# Offline Support Configuration Guide

This guide explains how to configure, monitor, and troubleshoot offline support in STOM.

## Configuration Settings

All settings are in `STOM.App/wwwroot/appsettings.json`:

```json
{
  "Offline": {
    "EnableOfflineSupport": true,              // Master control - enables/disables entire feature
    "EnableServiceWorkerInDevelopment": true,  // Allow service worker registration in dev
    "CacheDurationMinutes": 60,                // How long to keep cached game data (minutes)
    "MaxPendingScores": 100                    // Maximum scores to queue for sync
  }
}
```

## Enabling/Disabling Offline Support

### Quick Enable
Set in `appsettings.json`:
```json
"Offline": {
  "EnableOfflineSupport": true
}
```

The app will:
- Initialize IndexedDB for persistent storage
- Register the service worker (if development flag allows)
- Activate offline sync queue
- Display offline status in the UI

### Quick Disable
Set in `appsettings.json`:
```json
"Offline": {
  "EnableOfflineSupport": false
}
```

The app will:
- Skip offline initialization (no IndexedDB, no service worker)
- All API calls go through network only
- No pending score persistence
- Configuration gate happens early—minimal performance impact

## Service Worker Configuration

### Development Mode

By default, the service worker is **disabled in development** to avoid caching issues during active development.

To enable it in development:

**Option 1: Configuration**
```json
"Offline": {
  "EnableServiceWorkerInDevelopment": true
}
```

**Option 2: Query Parameter (Temporary)**
```
http://localhost:5049/?swdev=1
```

**Option 3: LocalStorage Flag (Persistent)**
In browser console:
```javascript
localStorage.setItem('stom-enable-sw-dev', 'true');
// Reload page
```

To disable again:
```javascript
localStorage.removeItem('stom-enable-sw-dev');
// Reload page
```

### Production Mode

Service worker is always enabled in production (unless `EnableOfflineSupport` is false).

## Monitoring Offline Status

### Browser Console

When network status changes, messages appear in console:

```
Network status changed: Online
Network status changed: Offline
Initializing app offline services...
Offline services initialized
```

### Developer Tools - Application Tab

**IndexedDB**
- Browse cached data: DevTools → Application → IndexedDB → STOM_DB
- Stores: `game_cache`, `pending_scores`, `sync_queue`

**Service Worker**
- View registration: DevTools → Application → Service Workers
- View cache: DevTools → Application → Cache Storage

**LocalStorage**
- View settings: DevTools → Application → Local Storage
- Key: `stom-enable-sw-dev` (presence = enabled, absent = disabled)

## Pending Score Queue

### Viewing Pending Scores

In browser console:
```javascript
// Get pending scores from IndexedDB
db.pending_scores.getAll().then(scores => console.log(scores));
```

Or inspect via DevTools:
1. Open Application tab
2. Navigate to IndexedDB → STOM_DB → pending_scores
3. View all entries (key = gameId, value = score)

### Manual Sync

If sync doesn't happen automatically on reconnect:

```javascript
// Manually trigger sync (requires app to have SyncService)
// This is for debugging only—automatic sync is preferred
```

### Clearing Pending Scores

**Via Browser**
1. DevTools → Application → IndexedDB → STOM_DB
2. Right-click `pending_scores` → Clear

**Programmatically**
```javascript
// In app console (requires app to be running)
// SyncService will handle pending queue
```

## Clearing Offline Cache

### Clear All Offline Data

**Service Worker Cache**
1. DevTools → Application → Cache Storage
2. Right-click cache → Delete

**IndexedDB**
1. DevTools → Application → IndexedDB → STOM_DB
2. Right-click database → Delete Database

**LocalStorage**
1. DevTools → Application → Local Storage → Select site
2. Find keys starting with `stom-` and delete

**All at Once** (Browser console)
```javascript
// Clear all caches
navigator.caches.keys().then(names => {
  names.forEach(name => navigator.caches.delete(name));
});

// Clear IndexedDB
indexedDB.databases().forEach(db => indexedDB.deleteDatabase(db.name));

// Clear LocalStorage
Object.keys(localStorage).filter(k => k.startsWith('stom-')).forEach(k => localStorage.removeItem(k));
```

## Troubleshooting

### Service Worker Not Registering

**Symptoms**
- No service worker in DevTools
- Network requests always go live

**Causes & Solutions**
1. `EnableServiceWorkerInDevelopment` is false → Set to true
2. Running in production without `EnableOfflineSupport` → Check config
3. Browser doesn't support service workers → Use Edge/Chrome/Firefox
4. HTTPS required (production) → Ensure site is HTTPS

### Offline Mode Not Activated

**Symptoms**
- Offline status shows as "Online" even when disconnected
- Cannot queue scores while offline

**Causes & Solutions**
1. `EnableOfflineSupport` is false → Set to true
2. OfflineCapabilityService not initialized → Check browser console for errors
3. Network status detection broken → Clear cache and restart
4. `navigator.onLine` not working → Ensure site is served over HTTP/HTTPS

### Pending Scores Not Syncing

**Symptoms**
- Scores show in pending queue but don't sync after reconnect
- SyncService fails silently

**Causes & Solutions**
1. API server unreachable → Verify API is running on correct port (5022)
2. CORS misconfigured → Check API CORS settings
3. Sync service not initialized → Check browser console for initialization errors
4. Max retries exceeded → Check server logs for API errors

**Manual Fix**
```javascript
// Reload page to retry initialization
location.reload();
```

### Cache Returned When Should Be Fresh

**Symptoms**
- Stale game data displayed
- Changes made on server not reflected in app

**Solutions**
1. Increase `CacheDurationMinutes` to prevent long caching
2. Clear cache: DevTools → Application → Cache Storage → Delete
3. Force fresh fetch: Hold Ctrl+Shift+R (Windows) or Cmd+Shift+R (Mac)
4. Set `CacheDurationMinutes` to 0 to disable caching

### IndexedDB Errors

**Symptoms**
- Console errors: "IndexedDB initialization failed"
- Offline storage unavailable

**Solutions**
1. Clear IndexedDB: DevTools → Application → IndexedDB → Delete Database
2. Check browser storage quota: May need to clear other site data
3. Restart browser
4. Try different browser (some older versions have issues)

## Performance Considerations

- **IndexedDB**: Async operations, non-blocking
- **Service Worker**: Runs in separate thread, minimal main-thread impact
- **Cache**: 60-minute TTL balances freshness vs. bandwidth
- **Queue**: Limited to 100 pending scores to prevent memory issues

## Security Notes

- Service worker handles only offline resources and safe API patterns
- Sensitive data (auth tokens) not cached by service worker
- Pending score queue is local storage only—not transmitted until online
- Cache validation ensures stale data not served when fresh data available

## Testing Offline Features

### Manual Network Simulation

**DevTools Method (Chrome/Edge)**
1. Open DevTools (F12)
2. Go to Network tab
3. Click the throttling dropdown (usually "No throttling")
4. Select "Offline"
5. App should detect and show offline mode
6. Try submitting scores—should queue in IndexedDB
7. Set back to "No throttling"
8. Scores should auto-sync

### Testing Service Worker

```javascript
// In browser console while service worker is registered
navigator.serviceWorker.ready.then(reg => {
  console.log('Service Worker installed:', reg);
  console.log('Scope:', reg.scope);
});
```

## Disabling Offline for Specific Environments

### Staging (All Offline Features Off)

```json
{
  "Offline": {
    "EnableOfflineSupport": false,
    "EnableServiceWorkerInDevelopment": false
  }
}
```

### Testing (Offline On, Service Worker Off)

```json
{
  "Offline": {
    "EnableOfflineSupport": true,
    "EnableServiceWorkerInDevelopment": false
  }
}
```

This allows testing IndexedDB queue without service worker caching interference.

## Related Documentation

- [README.md](../README.md) - Feature overview
- [QUICKSTART.md](../QUICKSTART.md) - Getting started
- Service Worker Implementation: [STOM.App/wwwroot/service-worker.js](../STOM.App/wwwroot/service-worker.js)
- Offline Services: [STOM.App/Services/](../STOM.App/Services/)
