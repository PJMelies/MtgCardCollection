using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;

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

        account.MapGet("/login", (string? returnUrl) =>
                Results.Challenge(
                    new AuthenticationProperties { RedirectUri = ReturnUrl.Sanitize(returnUrl) },
                    [GoogleDefaults.AuthenticationScheme]))
            .AllowAnonymous();

        account.MapPost("/logout", async (HttpContext context) =>
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.LocalRedirect("/login");
            })
            .WithMetadata(new RequireAntiforgeryTokenAttribute());

        return endpoints;
    }
}
