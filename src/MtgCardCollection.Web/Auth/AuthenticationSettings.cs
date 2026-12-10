namespace MtgCardCollection.Web.Auth;

/// <summary>Binds the <c>Authentication</c> config section. Keep values in user-secrets / App Service settings.</summary>
public sealed class AuthenticationSettings
{
    public const string SectionName = "Authentication";

    /// <summary>Emails allowed to sign in (case-insensitive). Empty means nobody can.</summary>
    public string[] AllowedEmails { get; set; } = [];
}
