using Microsoft.JSInterop;

namespace STOM.App.Services;

public class IndexedDbService
{
    private readonly IJSRuntime _jsRuntime;
    private IJSObjectReference? _module;
    private readonly ILogger<IndexedDbService> _logger;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _isInitialized;

    public IndexedDbService(IJSRuntime jsRuntime, ILogger<IndexedDbService> logger)
    {
        _jsRuntime = jsRuntime;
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

            _logger.LogInformation("Loading indexeddb.js module...");
            _module = await _jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/indexeddb.js");
            
            _logger.LogInformation("Calling initializeDb()...");
            await _module.InvokeVoidAsync("initializeDb");
            
            _logger.LogInformation("IndexedDB initialized successfully");
            Console.WriteLine("[DEBUG] IndexedDB initialized successfully");
            _isInitialized = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize IndexedDB");
            Console.WriteLine($"[ERROR] Failed to initialize IndexedDB: {ex.Message}");
            throw;
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    public async Task SetAsync(string storeName, string key, object value)
    {
        await EnsureInitializedAsync();

        try
        {
            _logger.LogInformation("Setting {StoreName}[{Key}] = {@Value}", storeName, key, value);
            await InvokeVoidWithRetryAsync("setItem", storeName, key, value);
            Console.WriteLine($"[DEBUG] Stored {storeName}[{key}]");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set item in {StoreName}", storeName);
            Console.WriteLine($"[ERROR] Failed to set {storeName}[{key}]: {ex.Message}");
            throw;
        }
    }

    public async Task<T?> GetAsync<T>(string storeName, string key)
    {
        await EnsureInitializedAsync();

        try
        {
            var result = await InvokeWithRetryAsync<T>("getItem", storeName, key);
            _logger.LogInformation("Retrieved {StoreName}[{Key}] = {@Result}", storeName, key, result);
            Console.WriteLine($"[DEBUG] Retrieved {storeName}[{key}]: {result != null}");
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get item from {StoreName}", storeName);
            Console.WriteLine($"[ERROR] Failed to get {storeName}[{key}]: {ex.Message}");
            return default;
        }
    }

    public async Task<List<T>> GetAllAsync<T>(string storeName)
    {
        await EnsureInitializedAsync();

        try
        {
            var result = await InvokeWithRetryAsync<List<T>>("getAllItems", storeName);
            _logger.LogInformation("Retrieved all items from {StoreName}: {Count} items", storeName, result?.Count ?? 0);
            Console.WriteLine($"[DEBUG] Retrieved {storeName}: {result?.Count ?? 0} items");
            return result ?? new();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all items from {StoreName}", storeName);
            Console.WriteLine($"[ERROR] Failed to getAll from {storeName}: {ex.Message}");
            return new();
        }
    }

    public async Task DeleteAsync(string storeName, string key)
    {
        await EnsureInitializedAsync();

        try
        {
            await InvokeVoidWithRetryAsync("deleteItem", storeName, key);
            _logger.LogInformation("Deleted {StoreName}[{Key}]", storeName, key);
            Console.WriteLine($"[DEBUG] Deleted {storeName}[{key}]");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete item from {StoreName}", storeName);
            Console.WriteLine($"[ERROR] Failed to delete {storeName}[{key}]: {ex.Message}");
        }
    }

    public async Task ClearStoreAsync(string storeName)
    {
        await EnsureInitializedAsync();

        try
        {
            await InvokeVoidWithRetryAsync("clearStore", storeName);
            _logger.LogInformation("Cleared {StoreName}", storeName);
            Console.WriteLine($"[DEBUG] Cleared {storeName}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear {StoreName}", storeName);
            Console.WriteLine($"[ERROR] Failed to clear {storeName}: {ex.Message}");
        }
    }

    private async Task EnsureInitializedAsync()
    {
        if (_isInitialized && _module != null)
            return;

        _logger.LogWarning("IndexedDbService not initialized, initializing now...");
        await InitializeAsync();
    }

    private static bool IsDatabaseNotInitialized(Exception ex)
    {
        return ex.Message.Contains("Database not initialized", StringComparison.OrdinalIgnoreCase);
    }

    private async Task InvokeVoidWithRetryAsync(string identifier, params object?[] args)
    {
        try
        {
            await _module!.InvokeVoidAsync(identifier, args);
        }
        catch (Exception ex) when (IsDatabaseNotInitialized(ex))
        {
            _logger.LogWarning(ex, "IndexedDB was not initialized during {Identifier}. Reinitializing and retrying.", identifier);
            _isInitialized = false;
            await InitializeAsync();

            try
            {
                await _module!.InvokeVoidAsync(identifier, args);
            }
            catch (Exception retryEx)
            {
                _logger.LogError(retryEx, "IndexedDB invoke failed after retry for {Identifier}.", identifier);
                throw;
            }
        }
    }

    private async Task<T?> InvokeWithRetryAsync<T>(string identifier, params object?[] args)
    {
        try
        {
            return await _module!.InvokeAsync<T>(identifier, args);
        }
        catch (Exception ex) when (IsDatabaseNotInitialized(ex))
        {
            _logger.LogWarning(ex, "IndexedDB was not initialized during {Identifier}. Reinitializing and retrying.", identifier);
            _isInitialized = false;
            await InitializeAsync();

            try
            {
                return await _module!.InvokeAsync<T>(identifier, args);
            }
            catch (Exception retryEx)
            {
                _logger.LogError(retryEx, "IndexedDB invoke failed after retry for {Identifier}.", identifier);
                throw;
            }
        }
    }
}
