using STOM.App.Models;
using System.Net.Http.Json;

namespace STOM.App.Services;

public class AuthService
{
    private readonly HttpClient _httpClient;
    private string _currentRole = "Anonymous";
    private string _currentUser = "Guest";
    private bool _isAuthenticated;

    public AuthService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public string CurrentRole 
    { 
        get => _currentRole;
        private set
        {
            if (_currentRole != value)
            {
                _currentRole = value;
                OnRoleChanged?.Invoke(this, value);
                Console.WriteLine($"[DEBUG] AuthService: Role changed to {value}");
            }
        }
    }

    public string CurrentUser 
    { 
        get => _currentUser;
        private set => _currentUser = value;
    }

    public event EventHandler<string>? OnRoleChanged;

    public bool IsAuthenticated => _isAuthenticated;

    public async Task<bool> LoginAsync(string username, string password)
    {
        using var response = await _httpClient.PostAsJsonWithCredentialsAsync(
            "auth/login",
            new LoginRequest { Username = username, Password = password });

        if (!response.IsSuccessStatusCode)
            return false;

        var user = await response.Content.ReadFromJsonAsync<AuthUser>();
        if (user == null)
            return false;

        _isAuthenticated = true;
        CurrentUser = user.Username;
        CurrentRole = user.Role;
        return true;
    }

    public async Task LogoutAsync()
    {
        using var response = await _httpClient.PostWithCredentialsAsync("auth/logout");
        _isAuthenticated = false;
        CurrentUser = "Guest";
        CurrentRole = "Anonymous";
    }

    public async Task<bool> RestoreSessionAsync()
    {
        try
        {
            var user = await _httpClient.GetFromJsonWithCredentialsAsync<AuthUser>("auth/me");
            if (user == null)
                return false;

            _isAuthenticated = true;
            CurrentUser = user.Username;
            CurrentRole = user.Role;
            return true;
        }
        catch (HttpRequestException)
        {
            _isAuthenticated = false;
            CurrentUser = "Guest";
            CurrentRole = "Anonymous";
            return false;
        }
    }

    public bool IsInRole(string role) => CurrentRole == role;
}
