namespace STOM.App.Services;

public class AppInitializationService
{
    private readonly IndexedDbService _indexedDbService;
    private readonly OfflineCapabilityService _offlineCapabilityService;
    private readonly SyncService _syncService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AppInitializationService> _logger;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _indexedDbReady;
    private bool _offlineReady;
    private bool _syncReady;
    private bool _isInitialized;

    public AppInitializationService(
        IndexedDbService indexedDbService,
        OfflineCapabilityService offlineCapabilityService,
        SyncService syncService,
        IConfiguration configuration,
        ILogger<AppInitializationService> logger)
    {
        _indexedDbService = indexedDbService;
        _offlineCapabilityService = offlineCapabilityService;
        _syncService = syncService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized)
            return;

        await _initializeLock.WaitAsync();
        try
        {
            if (_isInitialized)
                return;

            var enableOfflineSupport = _configuration.GetValue<bool>("Offline:EnableOfflineSupport");
            if (!enableOfflineSupport)
            {
                _logger.LogInformation("Offline support is disabled in configuration");
                _isInitialized = true;
                return;
            }

            _logger.LogInformation("Initializing app offline services...");

            if (!_indexedDbReady)
            {
                try
                {
                    await _indexedDbService.InitializeAsync();
                    _indexedDbReady = true;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "IndexedDB initialization failed. Offline persistence will be unavailable.");
                }
            }

            if (!_offlineReady)
            {
                try
                {
                    await _offlineCapabilityService.InitializeAsync();
                    _offlineReady = true;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Offline capability initialization failed. Network status tracking unavailable.");
                }
            }

            if (_indexedDbReady && _offlineReady && !_syncReady)
            {
                try
                {
                    await _syncService.InitializeAsync();
                    _syncReady = true;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Offline sync initialization failed. Pending queue sync unavailable.");
                }
            }
            else if (!_indexedDbReady || !_offlineReady)
            {
                _logger.LogInformation("Skipping sync initialization because prerequisites are unavailable.");
            }

            _isInitialized = _indexedDbReady && _offlineReady && _syncReady;
            if (_isInitialized)
            {
                _logger.LogInformation("Offline services initialized");
            }
            else
            {
                _logger.LogWarning(
                    "Offline services partially initialized (IndexedDb: {IndexedDbReady}, Offline: {OfflineReady}, Sync: {SyncReady}). Will retry on next initialization call.",
                    _indexedDbReady,
                    _offlineReady,
                    _syncReady);
            }
        }
        finally
        {
            _initializeLock.Release();
        }
    }
}
