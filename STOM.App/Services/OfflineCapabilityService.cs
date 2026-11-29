using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace STOM.App.Services;

public class OfflineCapabilityService : IAsyncDisposable
{
    private readonly IJSRuntime _jsRuntime;
    private readonly IWebAssemblyHostEnvironment _hostEnvironment;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OfflineCapabilityService> _logger;
    private bool _isOnline = true;
    private bool _useCachedData;
    private bool _isInitialized;
    private DotNetObjectReference<OfflineCapabilityService>? _dotNetRef;
    private string? _listenerId;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);

    public event EventHandler<bool>? OnlineStatusChanged;

    public OfflineCapabilityService(
        IJSRuntime jsRuntime,
        IWebAssemblyHostEnvironment hostEnvironment,
        IConfiguration configuration,
        ILogger<OfflineCapabilityService>? logger)
    {
        _jsRuntime = jsRuntime;
        _hostEnvironment = hostEnvironment;
        _configuration = configuration;
        _logger = logger ?? NullLogger<OfflineCapabilityService>.Instance;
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

            _dotNetRef ??= DotNetObjectReference.Create(this);
            _isOnline = await _jsRuntime.InvokeAsync<bool>("isOnline");
            _listenerId = await _jsRuntime.InvokeAsync<string>("window.setupOnlineStatusListener", _dotNetRef);
            var enableServiceWorkerInDevelopment = _configuration.GetValue<bool>("Offline:EnableServiceWorkerInDevelopment");
            await _jsRuntime.InvokeVoidAsync(
                "window.registerServiceWorkerIfEnabled",
                _hostEnvironment.IsDevelopment(),
                enableServiceWorkerInDevelopment);

            try
            {
                _useCachedData = await _jsRuntime.InvokeAsync<bool>("window.getUseCachedDataPreference");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read cache preference. Defaulting to disabled.");
                _useCachedData = false;
            }

            _isInitialized = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initializing offline capability service.");
            throw;
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    [JSInvokable]
    public void OnOnlineStatusChanged(bool isOnline)
    {
        _isOnline = isOnline;
        OnlineStatusChanged?.Invoke(this, isOnline);
    }

    public bool IsOnline => _isOnline;

    public bool IsOffline => !_isOnline;

    public bool UseCachedData => _useCachedData;

    public async Task SetUseCachedDataAsync(bool useCachedData)
    {
        _useCachedData = useCachedData;

        try
        {
            await _jsRuntime.InvokeVoidAsync("window.setUseCachedDataPreference", useCachedData);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist cached-data preference.");
        }
    }

    public async Task<bool> CheckNetworkAsync()
    {
        try
        {
            _isOnline = await _jsRuntime.InvokeAsync<bool>("isOnline");
            return _isOnline;
        }
        catch
        {
            return false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_listenerId))
            {
                await _jsRuntime.InvokeVoidAsync("window.removeOnlineStatusListener", _listenerId);
            }
        }
        catch
        {
            // Best-effort cleanup during disposal.
        }
        finally
        {
            _dotNetRef?.Dispose();
            _initializeLock.Dispose();
        }
    }
}
