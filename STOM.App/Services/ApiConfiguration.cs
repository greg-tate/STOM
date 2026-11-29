using Microsoft.AspNetCore.Components;

namespace STOM.App.Services;

/// <summary>
/// Centralized configuration for API endpoints.
/// Resolves the API base URL dynamically at runtime based on the app's host.
/// Supports localhost, LAN, and remote deployment scenarios.
/// </summary>
public class ApiConfiguration
{
    private readonly NavigationManager _navigationManager;
    private readonly ILogger<ApiConfiguration> _logger;
    private string? _cachedApiBaseUrl;

    public ApiConfiguration(NavigationManager navigationManager, ILogger<ApiConfiguration> logger)
    {
        _navigationManager = navigationManager;
        _logger = logger;
    }

    /// <summary>
    /// Gets the API base URL with trailing slash (e.g., "http://localhost:5022/api/").
    /// Dynamically derived from the current browser URL.
    /// </summary>
    public string ApiBaseUrl
    {
        get
        {
            if (!string.IsNullOrEmpty(_cachedApiBaseUrl))
                return _cachedApiBaseUrl;

            try
            {
                var baseAddress = _navigationManager.BaseUri;
                var baseUri = new Uri(baseAddress);
                var apiPort = GetApiPortForEnvironment(baseUri);
                var scheme = baseUri.Scheme; // http or https from browser
                var host = baseUri.Host;

                _cachedApiBaseUrl = $"{scheme}://{host}:{apiPort}/api/";
                _logger.LogInformation("Resolved API base URL: {ApiBaseUrl}", _cachedApiBaseUrl);
                return _cachedApiBaseUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to resolve API base URL, falling back to localhost");
                _cachedApiBaseUrl = "http://localhost:5022/api/";
                return _cachedApiBaseUrl;
            }
        }
    }

    /// <summary>
    /// Gets the full URL to the Swagger UI endpoint on the API server.
    /// </summary>
    public string SwaggerUrl => GetApiUrl("swagger/index.html");

    /// <summary>
    /// Gets the full URL to the Scalar API documentation.
    /// </summary>
    public string ScalarUrl => GetApiUrl("scalar/v1");

    /// <summary>
    /// Constructs a full URL for a given API path.
    /// </summary>
    private string GetApiUrl(string path)
    {
        var baseAddress = _navigationManager.BaseUri;
        var baseUri = new Uri(baseAddress);
        var apiPort = GetApiPortForEnvironment(baseUri);
        var scheme = baseUri.Scheme;
        var host = baseUri.Host;
        return $"{scheme}://{host}:{apiPort}/{path}";
    }

    /// <summary>
    /// Determines the API port based on the host environment.
    /// Development and localhost use port 5022.
    /// LAN and remote deployments derive it from configuration or use 5022 as default.
    /// </summary>
    private static int GetApiPortForEnvironment(Uri browserUri)
    {
        var host = browserUri.Host.ToLowerInvariant();

        // For localhost and loopback, always use development port
        if (host == "localhost" || host == "127.0.0.1")
            return 5022;

        // For LAN (10.x, 192.168.x, 172.16-31.x) and remote, use 5022 by default
        // In production, use the same scheme and hostname with API port
        // (This assumes the reverse proxy or load balancer handles port routing)
        return 5022; // Can be overridden per environment
    }
}
