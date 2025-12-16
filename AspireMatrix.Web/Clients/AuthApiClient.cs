using System.Net.Http.Json;

using Microsoft.Extensions.Options;

namespace AspireMatrix.Web.Clients;

public sealed class AuthApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IOptions<WebUserOptions> _userOptions;

    public AuthApiClient(HttpClient httpClient, IOptions<WebUserOptions> userOptions)
    {
        _httpClient = httpClient;
        _userOptions = userOptions;
    }

    public async Task<(string Token, DateTimeOffset ExpiresAt)> RequestTokenAsync(CancellationToken cancellationToken)
    {
        var request = new LoginRequest(_userOptions.Value.UserName, _userOptions.Value.Password);

        var response = await _httpClient.PostAsJsonAsync("/api/auth/login", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // Try registering the user if login failed.
            var registerResponse = await _httpClient.PostAsJsonAsync(
                "/api/auth/register",
                new RegisterRequest(_userOptions.Value.UserName, _userOptions.Value.Password),
                cancellationToken);

            registerResponse.EnsureSuccessStatusCode();

            response = await _httpClient.PostAsJsonAsync("/api/auth/login", request, cancellationToken);
            response.EnsureSuccessStatusCode();
        }

        var payload = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: cancellationToken);
        if (payload is null || string.IsNullOrWhiteSpace(payload.AccessToken))
        {
            throw new InvalidOperationException("Failed to retrieve access token.");
        }

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(_userOptions.Value.TokenCacheMinutes);
        return (payload.AccessToken, expiresAt);
    }
}

file record LoginRequest(string UserName, string Password);
file record RegisterRequest(string UserName, string Password);

file record TokenResponse(string AccessToken, string TokenType);
