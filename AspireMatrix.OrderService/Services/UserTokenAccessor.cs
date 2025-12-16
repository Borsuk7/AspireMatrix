using Microsoft.AspNetCore.Http;

namespace AspireMatrix.OrderService.Services;

public class UserTokenAccessor(IHttpContextAccessor accessor)
{
    public string? GetTokenFromCurrentRequest()
    {
        var header = accessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        const string bearerPrefix = "Bearer ";
        return header.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase)
            ? header[bearerPrefix.Length..].Trim()
            : header.Trim();
    }
}
