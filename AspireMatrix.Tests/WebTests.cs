using AspireMatrix.Shared;

using Microsoft.Extensions.Logging;

namespace AspireMatrix.Tests;

public class WebTests
{
    private static readonly TimeSpan _defaultTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task GetWebResourceRootReturnsOkStatusCode()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var appHost =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.AspireMatrix_AppHost>(cancellationToken);
        appHost.Services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Debug);
            logging.AddFilter(appHost.Environment.ApplicationName, LogLevel.Debug);
            logging.AddFilter("Aspire.", LogLevel.Debug);
        });
        appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
        {
            clientBuilder.AddStandardResilienceHandler();
        });

        await using var app = await appHost.BuildAsync(cancellationToken).WaitAsync(_defaultTimeout, cancellationToken);
        await app.StartAsync(cancellationToken).WaitAsync(_defaultTimeout, cancellationToken);

        // Act
        var httpClient = app.CreateHttpClient(ResourceNames.Web);
        await app.ResourceNotifications.WaitForResourceHealthyAsync(ResourceNames.Web, cancellationToken)
            .WaitAsync(_defaultTimeout, cancellationToken);
        var response = await httpClient.GetAsync("/", cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
