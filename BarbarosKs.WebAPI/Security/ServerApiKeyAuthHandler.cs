using Microsoft.AspNetCore.Authorization;

namespace BarbarosKs.WebAPI.Security;

public class ServerApiKeyRequirement : IAuthorizationRequirement { }

public class ServerApiKeyAuthHandler(IConfiguration configuration) : AuthorizationHandler<ServerApiKeyRequirement>
{
    private readonly IConfiguration _configuration = configuration;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ServerApiKeyRequirement requirement)
    {
        // Gelen isteğin Header'larını kontrol et
        var httpContext = (context.Resource as HttpContext)!;
        if (!httpContext.Request.Headers.TryGetValue("X-Server-Api-Key", out var apiKeyFromRequest))
            return Task.CompletedTask;
            
        // appsettings'deki anahtarı al
        var correctApiKey = _configuration["ServerApiKey"];

        // Eğer istekteki anahtar ile bizim anahtarımız eşleşiyorsa, yetki ver.
        if (!string.IsNullOrEmpty(correctApiKey) && apiKeyFromRequest.ToString() == correctApiKey)
        {
            context.Succeed(requirement);
        }

        // Eğer eşleşmiyorsa veya Header yoksa, yetki verme (metot bir şey yapmadan biter).
        return Task.CompletedTask;
    }
}