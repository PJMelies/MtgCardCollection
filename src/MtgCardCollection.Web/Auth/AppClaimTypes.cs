using System.Globalization;
using System.Security.Claims;

namespace MtgCardCollection.Web.Auth;

public static class AppClaimTypes
{
    /// <summary>Our internal <c>AppUser.Id</c>, added to the auth cookie at sign-in.</summary>
    public const string UserId = "mtg:user_id";
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>The signed-in user's internal id. Throws if the cookie doesn't carry one.</summary>
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(AppClaimTypes.UserId)
            ?? throw new InvalidOperationException("The current principal has no user id claim.");
        return int.Parse(value, CultureInfo.InvariantCulture);
    }
}
