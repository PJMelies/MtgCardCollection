using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace MtgCardCollection.Web.Auth;

internal static class AccountEndpoints
{
    /// <summary>
    /// Login/logout are plain HTTP endpoints, not Blazor routes: the OAuth redirect and cookie writes need a real
    /// request/response, which an interactive circuit doesn't have. Reach them with a full page load.
    /// </summary>
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var account = endpoints.MapGroup("/account");

        // GET /account/login?provider=Google&returnUrl=/ issues the provider's challenge.
        account.MapGet("/login", async (string? provider, string? returnUrl, IAuthenticationSchemeProvider schemes) =>
                await ExternalProviders.IsRegisteredAsync(schemes, provider)
                    ? Results.Challenge(
                        new AuthenticationProperties { RedirectUri = ReturnUrl.Sanitize(returnUrl) },
                        [provider!])
                    : Results.LocalRedirect("/login"))
            .AllowAnonymous();

        account.MapPost("/logout", async (HttpContext context) =>
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.LocalRedirect("/");
            })
            .WithMetadata(new RequireAntiforgeryTokenAttribute());

        return endpoints;
    }
}
