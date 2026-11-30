using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using STOM.App;
using STOM.App.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Register configuration service (before HttpClient)
builder.Services.AddScoped<ApiConfiguration>();

// HttpClient factory uses ApiConfiguration for the base address
builder.Services.AddScoped(sp =>
{
    var apiConfig = sp.GetRequiredService<ApiConfiguration>();
    return new HttpClient { BaseAddress = new Uri(apiConfig.ApiBaseUrl) };
});

// Register all services - Offline support controlled by Offline:EnableOfflineSupport config
builder.Services.AddScoped<IndexedDbService>();
builder.Services.AddScoped<ApiService>();
builder.Services.AddScoped<AdminApiService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CacheService>();
builder.Services.AddScoped<OfflineStorageService>();
builder.Services.AddScoped<OfflineCapabilityService>();
builder.Services.AddScoped<SyncService>();
builder.Services.AddScoped<AppInitializationService>();

var host = builder.Build();

await host.RunAsync();








