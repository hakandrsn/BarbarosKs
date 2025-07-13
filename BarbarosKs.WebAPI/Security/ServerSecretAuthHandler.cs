using Microsoft.AspNetCore.Authorization;

namespace BarbarosKs.WebAPI.Security;

public class ServerSecretRequirement : IAuthorizationRequirement { }

public class ServerSecretAuthHandler(IConfiguration configuration) : AuthorizationHandler<ServerSecretRequirement>
{
    private readonly IConfiguration _configuration = configuration;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ServerSecretRequirement requirement)
    {
        // Gelen isteğin Header'larını kontrol et
        var httpContext = (context.Resource as HttpContext)!;
        if (!httpContext.Request.Headers.TryGetValue("X-Server-Secret", out var secretFromRequest))
            return Task.CompletedTask;
        // appsettings'deki anahtarı al
        var correctSecret = _configuration["ServerToServerSecret"];

        // Eğer istekteki anahtar ile bizim anahtarımız eşleşiyorsa, yetki ver.
        if (secretFromRequest.ToString() == correctSecret)
        {
            context.Succeed(requirement);
        }

        // Eğer eşleşmiyorsa veya Header yoksa, yetki verme (metot bir şey yapmadan biter).
        return Task.CompletedTask;
    }
}