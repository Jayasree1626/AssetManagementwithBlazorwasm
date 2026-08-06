using AssetManagement.Client;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using AssetManagement.Client.Services;
using AssetManagement.Client.HttpHandlers;
using AssetManagement.Client.Authentication;
using Microsoft.AspNetCore.Components.Authorization;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp =>
{
    var cookieHandler = new CookieCredentialsHandler
    {
        InnerHandler = new HttpClientHandler()
    };

    return new HttpClient(cookieHandler)
    {
        BaseAddress = new Uri("https://localhost:7044/")
    };
});
builder.Services.AddScoped<IAssetApiService, AssetApiService>();

builder.Services.AddAuthorizationCore();

builder.Services.AddScoped<
    CookieAuthenticationStateProvider>();

builder.Services.AddScoped<
    AuthenticationStateProvider>(
        serviceProvider =>
            serviceProvider.GetRequiredService<
                CookieAuthenticationStateProvider>());

await builder.Build().RunAsync();
