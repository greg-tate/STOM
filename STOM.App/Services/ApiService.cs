using STOM.App.Models;
using System.Net;

namespace STOM.App.Services;

public class ApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ApiService> _logger;
    private readonly CacheService _cacheService;
    private readonly OfflineStorageService _offlineStorageService;
    private readonly OfflineCapabilityService _offlineCapabilityService;

    public event EventHandler<string>? SyncStatusChanged;

    public ApiService(
        HttpClient httpClient,
        ILogger<ApiService> logger,
        CacheService cacheService,
        OfflineStorageService offlineStorageService,
        OfflineCapabilityService offlineCapabilityService)
    {
        _httpClient = httpClient;
        _logger = logger;
        _cacheService = cacheService;
        _offlineStorageService = offlineStorageService;
        _offlineCapabilityService = offlineCapabilityService;
    }

    public async Task<List<Game>> GetAllGamesAsync()
    {
        try
        {
            var games = await _httpClient.GetFromJsonWithCredentialsAsync<List<Game>>("games") ?? new();
            await _cacheService.CacheGamesAsync(games);
            return games;
        }
        catch (HttpRequestException ex) when (IsNetworkFailure(ex))
        {
            if (_offlineCapabilityService.UseCachedData)
            {
                _logger.LogInformation("Offline: returning cached games by user selection");
                var cached = await _cacheService.GetCachedGamesAsync();
                return cached ?? new();
            }

            _logger.LogInformation("Offline: cached games not returned because cached-data mode is disabled");
            return new();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching all games");

            if (_offlineCapabilityService.IsOffline)
            {
                if (_offlineCapabilityService.UseCachedData)
                {
                    _logger.LogInformation("Offline: returning cached games by user selection");
                    var cached = await _cacheService.GetCachedGamesAsync();
                    if (cached != null)
                    {
                        return cached;
                    }
                }
                else
                {
                    _logger.LogInformation("Offline: cached games not returned because cached-data mode is disabled");
                }
            }

            return new();
        }
    }

    public async Task<Game?> GetGameAsync(int gameId)
    {
        try
        {
            var result = await _httpClient.GetFromJsonWithCredentialsAsync<Game>($"games/{gameId}");
            if (result != null)
            {
                await _cacheService.CacheGameAsync(result);
            }
            _logger.LogInformation("Successfully fetched game {GameId}", gameId);
            return result;
        }
        catch (HttpRequestException ex) when (IsNetworkFailure(ex))
        {
            if (_offlineCapabilityService.UseCachedData)
            {
                _logger.LogInformation("Offline: returning cached game {GameId} by user selection", gameId);
                var cached = await _cacheService.GetCachedGameAsync(gameId);
                return cached;
            }

            _logger.LogInformation("Offline: cached game {GameId} not returned because cached-data mode is disabled", gameId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching game {GameId}", gameId);

            if (_offlineCapabilityService.IsOffline)
            {
                if (_offlineCapabilityService.UseCachedData)
                {
                    _logger.LogInformation("Offline: returning cached game {GameId} by user selection", gameId);
                    var cached = await _cacheService.GetCachedGameAsync(gameId);
                    if (cached != null)
                    {
                        return cached;
                    }
                }
                else
                {
                    _logger.LogInformation("Offline: cached game {GameId} not returned because cached-data mode is disabled", gameId);
                }
            }

            return null;
        }
    }

    public async Task<Score?> AddScoreAsync(int gameId, int value)
    {
        try
        {
            var request = new AddScoreRequest { Value = value };
            using var response = await _httpClient.PostAsJsonWithCredentialsAsync($"games/{gameId}/scores", request);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                _logger.LogWarning("Unauthorized score submission attempt for game {GameId}", gameId);
                return null;
            }
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<Score>();
            _logger.LogInformation("Successfully added score for game {GameId}", gameId);
            return result;
        }
        catch (HttpRequestException ex) when (IsNetworkFailure(ex))
        {
            _logger.LogError(ex, "Network error adding score for game {GameId} - treating as offline", gameId);
            Console.WriteLine($"[DEBUG] Network error detected - queuing score offline");
            
            await _offlineStorageService.AddPendingScoreAsync(gameId, value);
            SyncStatusChanged?.Invoke(this, $"Score queued (pending: {_offlineStorageService.GetPendingCount()})");

            return new Score
            {
                GameId = gameId,
                Value = value,
                CreatedAt = DateTime.UtcNow,
                IsPending = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding score for game {GameId}", gameId);

            if (_offlineCapabilityService.IsOffline)
            {
                _logger.LogInformation("Offline: queueing score for game {GameId}", gameId);
                await _offlineStorageService.AddPendingScoreAsync(gameId, value);
                SyncStatusChanged?.Invoke(this, $"Score queued (pending: {_offlineStorageService.GetPendingCount()})");

                return new Score
                {
                    GameId = gameId,
                    Value = value,
                    CreatedAt = DateTime.UtcNow,
                    IsPending = true
                };
            }

            return null;
        }
    }

    public async Task<bool> SyncPendingScoresAsync()
    {
        var pendingScores = _offlineStorageService.GetPendingScores();

        if (pendingScores.Count == 0)
        {
            _logger.LogInformation("No pending scores to sync");
            return true;
        }

        _logger.LogInformation("Syncing {Count} pending scores", pendingScores.Count);
        SyncStatusChanged?.Invoke(this, $"Syncing {pendingScores.Count} pending scores...");

        var synced = 0;
        foreach (var pending in pendingScores)
        {
            try
            {
                var request = new AddScoreRequest { Value = pending.Value };
                using var response = await _httpClient.PostAsJsonWithCredentialsAsync($"games/{pending.GameId}/scores", request);

                if (response.IsSuccessStatusCode)
                {
                    await _offlineStorageService.MarkSyncedAsync(pending.Id);
                    await _offlineStorageService.RemoveSyncedAsync(pending.Id);
                    synced++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing score {ScoreId}", pending.Id);
                break;
            }
        }

        await Task.Delay(500);
        var remaining = _offlineStorageService.GetPendingCount();
        if (remaining == 0)
        {
            SyncStatusChanged?.Invoke(this, "All scores synced!");
            _logger.LogInformation("Successfully synced {Count} scores", synced);
            return true;
        }
        else
        {
            SyncStatusChanged?.Invoke(this, $"Synced {synced}, {remaining} pending");
            return false;
        }
    }

    public int GetPendingScoreCount()
    {
        return _offlineStorageService.GetPendingCount();
    }

    private static bool IsNetworkFailure(HttpRequestException ex)
    {
        return ex.StatusCode == null
            || ex.InnerException?.Message.Contains("Failed to fetch", StringComparison.OrdinalIgnoreCase) == true;
    }
}
