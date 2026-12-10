using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.Extensions.Options;
using MtgCardCollection.Core.Accounts;

namespace MtgCardCollection.Web.Auth;

internal static partial class GoogleSignInHandler
{
    public const string Provider = "Google";

    /// <summary>
    /// Server-side allowlist check plus user upsert. Runs inside the Google handler after the token exchange, before
    /// the cookie is issued; failing here means no cookie is ever written.
    /// </summary>
    public static async Task OnCreatingTicketAsync(OAuthCreatingTicketContext context)
    {
        var services = context.HttpContext.RequestServices;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(GoogleSignInHandler));
        var settings = services.GetRequiredService<IOptions<AuthenticationSettings>>().Value;

        var subject = context.Identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = context.Identity?.FindFirst(ClaimTypes.Email)?.Value;
        var verified = IsEmailVerified(context.User);

        if (context.Identity is null || string.IsNullOrEmpty(subject)
            || !AllowedEmailPolicy.IsAllowed(email, verified, settings.AllowedEmails))
        {
            LogRejected(logger, email, verified);
            context.Fail("This account is not allowed to sign in.");
            return;
        }

        var displayName = context.Identity.FindFirst(ClaimTypes.Name)?.Value ?? email!;
        var accounts = services.GetRequiredService<IUserAccountService>();
        var userId = await accounts.SignInExternalAsync(
            new ExternalLogin(Provider, subject, email!, displayName),
            context.HttpContext.RequestAborted);

        context.Identity.AddClaim(new Claim(AppClaimTypes.UserId, userId.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        LogSignedIn(logger, userId);
    }

    /// <summary>Sends any remote failure (rejected allowlist, user cancelled, bad state) to the access-denied page.</summary>
    public static Task OnRemoteFailure(RemoteFailureContext context)
    {
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(GoogleSignInHandler));
        LogRemoteFailure(logger, context.Failure?.Message);
        context.Response.Redirect("/access-denied");
        context.HandleResponse();
        return Task.CompletedTask;
    }

    /// <summary>Reads <c>email_verified</c> from Google's userinfo JSON (a bool; tolerate a string too).</summary>
    internal static bool IsEmailVerified(JsonElement user) =>
        user.ValueKind == JsonValueKind.Object
        && user.TryGetProperty("email_verified", out var value)
        && (value.ValueKind == JsonValueKind.True
            || (value.ValueKind == JsonValueKind.String && bool.TryParse(value.GetString(), out var b) && b));

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejected Google sign-in for {Email} (verified: {EmailVerified})")]
    private static partial void LogRejected(ILogger logger, string? email, bool emailVerified);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} signed in with Google")]
    private static partial void LogSignedIn(ILogger logger, int userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Google sign-in failed: {Reason}")]
    private static partial void LogRemoteFailure(ILogger logger, string? reason);
}
