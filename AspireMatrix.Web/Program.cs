using AspireMatrix.Shared;
using AspireMatrix.Web;
using AspireMatrix.Web.Clients;
using AspireMatrix.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddRedisOutputCache(ResourceNames.Redis);

builder.Services.Configure<WebUserOptions>(builder.Configuration.GetSection(WebUserOptions.SectionName));

builder.Services.AddSingleton<AccessTokenProvider>();
builder.Services.AddTransient<JwtDelegatingHandler>();

builder.Services.AddHttpClient<AuthApiClient>(client =>
{
    client.BaseAddress = new Uri($"https+http://{ResourceNames.Auth}");
});

builder.Services.AddHttpClient<CatalogApiClient>(client =>
{
    client.BaseAddress = new Uri($"https+http://{ResourceNames.Catalog}");
}).AddHttpMessageHandler<JwtDelegatingHandler>();

builder.Services.AddHttpClient<OrderApiClient>(client =>
{
    client.BaseAddress = new Uri($"https+http://{ResourceNames.Orders}");
}).AddHttpMessageHandler<JwtDelegatingHandler>();

var recoveryClient = builder.Services.AddHttpClient<OrderRecoveryClient>(client =>
{
    client.BaseAddress = new Uri($"https+http://{ResourceNames.Orders}");
    // Allow the service's 30-second assessment to finish. Submit each recovery only once.
    client.Timeout = TimeSpan.FromSeconds(45);
}).AddHttpMessageHandler<JwtDelegatingHandler>();
#pragma warning disable EXTEXP0001 // Opt this POST out of the shared retry and per-attempt timeout policy.
recoveryClient.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

builder.Services.AddHttpClient<NotificationApiClient>(client =>
{
    client.BaseAddress = new Uri($"https+http://{ResourceNames.Notifications}");
}).AddHttpMessageHandler<JwtDelegatingHandler>();

builder.Services.AddHttpClient<PaymentApiClient>(client =>
{
    client.BaseAddress = new Uri($"https+http://{ResourceNames.Payments}");
}).AddHttpMessageHandler<JwtDelegatingHandler>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAntiforgery();

app.UseOutputCache();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.Run();
