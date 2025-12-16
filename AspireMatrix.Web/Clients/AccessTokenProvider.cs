using System.Net.Http.Headers;

using Microsoft.Extensions.Logging;

namespace AspireMatrix.Web.Clients;

public sealed class AccessTokenProvider
{
    private readonly AuthApiClient _authClient;
    private readonly ILogger<AccessTokenProvider> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private string? _cachedToken;
    private DateTimeOffset _expiresAt;

    public AccessTokenProvider(AuthApiClient authClient, ILogger<AccessTokenProvider> logger)
    {
        _authClient = authClient;
        _logger = logger;
    }

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (_cachedToken is not null && _expiresAt > DateTimeOffset.UtcNow)
        {
            return _cachedToken;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedToken is not null && _expiresAt > DateTimeOffset.UtcNow)
            {
                return _cachedToken;
            }

            var (token, expiresAt) = await _authClient.RequestTokenAsync(cancellationToken);
            _cachedToken = token;
            _expiresAt = expiresAt;

            _logger.LogInformation("Fetched new JWT expiring at {Expires}", expiresAt);
            return token;
        }
        finally
        {
            _lock.Release();
        }
    }
}

public sealed class JwtDelegatingHandler : DelegatingHandler
{
    private readonly AccessTokenProvider _provider;

    public JwtDelegatingHandler(AccessTokenProvider provider)
    {
        _provider = provider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _provider.GetTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken);
    }
}
