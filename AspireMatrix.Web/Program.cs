using AspireMatrix.ServiceDefaults;
using AspireMatrix.Shared;
using AspireMatrix.Web;
using AspireMatrix.Web.Components;

using Wolverine;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddRedisOutputCache(ResourceNames.Redis);

builder.Host.UseWolverine(o =>
{
    o.UseRabbitMqUsingNamedConnection(ResourceNames.RabbitMq)
        .AutoProvision();

    o.PublishMessage<string>()
        .ToRabbitQueue("test-queue")
        .UseDurableOutbox();
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpClient<WeatherApiClient>(client =>
{
    client.BaseAddress = new Uri($"https+http://{ResourceNames.Api}");
});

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
