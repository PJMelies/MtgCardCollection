namespace MtgCardCollection.Web.Auth;

public static class AllowedEmailPolicy
{
    public static bool IsAllowed(string? email, bool emailVerified, IEnumerable<string> allowedEmails) =>
        emailVerified
        && !string.IsNullOrWhiteSpace(email)
        && allowedEmails.Any(a => string.Equals(a.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));
}
