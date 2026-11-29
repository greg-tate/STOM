window.__stomOfflineListeners = window.__stomOfflineListeners || {};
window.__stomOfflineNextListenerId = window.__stomOfflineNextListenerId || 1;

window.setupOnlineStatusListener = function (dotnetRef) {
    const listenerId = `offline-listener-${window.__stomOfflineNextListenerId++}`;
    const updateStatus = () => {
        const isOnline = navigator.onLine;
        console.log('Network status changed:', isOnline ? 'Online' : 'Offline');
        dotnetRef.invokeMethodAsync('OnOnlineStatusChanged', isOnline);
    };

    window.addEventListener('online', updateStatus);
    window.addEventListener('offline', updateStatus);
    window.__stomOfflineListeners[listenerId] = updateStatus;

    updateStatus();
    return listenerId;
};

window.removeOnlineStatusListener = function (listenerId) {
    const handler = window.__stomOfflineListeners[listenerId];
    if (!handler) {
        return;
    }

    window.removeEventListener('online', handler);
    window.removeEventListener('offline', handler);
    delete window.__stomOfflineListeners[listenerId];
};

window.registerServiceWorkerIfEnabled = async function (isDevelopment, enableInDevelopment) {
    if (!('serviceWorker' in navigator)) {
        return false;
    }

    const queryFlag = new URLSearchParams(window.location.search).get('swdev') === '1';
    const localFlag = window.localStorage.getItem('stom-enable-sw-dev') === 'true';
    const shouldEnableInDevelopment = Boolean(enableInDevelopment || queryFlag || localFlag);

    if (isDevelopment && !shouldEnableInDevelopment) {
        try {
            const registrations = await navigator.serviceWorker.getRegistrations();
            for (const registration of registrations) {
                await registration.unregister();
            }
        } catch (err) {
            console.log('Service Worker cleanup in development failed:', err);
        }

        if ('caches' in window) {
            try {
                const keys = await caches.keys();
                for (const key of keys) {
                    if (key.startsWith('stom-')) {
                        await caches.delete(key);
                    }
                }
            } catch (err) {
                console.log('Cache cleanup in development failed:', err);
            }
        }

        return false;
    }

    try {
        await navigator.serviceWorker.register('/service-worker.js');
        return true;
    } catch (err) {
        console.log('Service Worker registration failed:', err);
        return false;
    }
};

window.persistData = function (key, data) {
    try {
        localStorage.setItem(key, JSON.stringify(data));
        return true;
    } catch (e) {
        console.error('Error persisting data:', e);
        return false;
    }
};

window.retrieveData = function (key) {
    try {
        const data = localStorage.getItem(key);
        return data ? JSON.parse(data) : null;
    } catch (e) {
        console.error('Error retrieving data:', e);
        return null;
    }
};

window.clearLocalStorage = function (key) {
    try {
        if (key) {
            localStorage.removeItem(key);
        } else {
            localStorage.clear();
        }
        return true;
    } catch (e) {
        console.error('Error clearing storage:', e);
        return false;
    }
};

window.getLocalStorageKeys = function () {
    try {
        return Object.keys(localStorage);
    } catch (e) {
        console.error('Error getting keys:', e);
        return [];
    }
};

window.isOnline = function () {
    return navigator.onLine;
};

window.setUseCachedDataPreference = function (enabled) {
    try {
        localStorage.setItem('stom-use-cached-data', JSON.stringify(Boolean(enabled)));
    } catch (e) {
        console.error('Error setting cached-data preference:', e);
    }
};

window.getUseCachedDataPreference = function () {
    try {
        const value = localStorage.getItem('stom-use-cached-data');
        return value ? JSON.parse(value) === true : false;
    } catch (e) {
        console.error('Error reading cached-data preference:', e);
        return false;
    }
};
