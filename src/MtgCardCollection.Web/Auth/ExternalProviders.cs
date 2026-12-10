using Microsoft.AspNetCore.Authentication;

namespace MtgCardCollection.Web.Auth;

public static class ExternalProviders
{
    /// <summary>
    /// Registered remote sign-in schemes (Google today; Microsoft etc. later). Remote handlers are the ones that
    /// implement <see cref="IAuthenticationRequestHandler"/> to process their own callback path.
    /// </summary>
    public static async Task<IReadOnlyList<AuthenticationScheme>> GetAsync(IAuthenticationSchemeProvider schemes) =>
        [.. (await schemes.GetRequestHandlerSchemesAsync()).OrderBy(s => s.DisplayName ?? s.Name)];

    public static async Task<bool> IsRegisteredAsync(IAuthenticationSchemeProvider schemes, string? provider) =>
        !string.IsNullOrEmpty(provider)
        && (await GetAsync(schemes)).Any(s => string.Equals(s.Name, provider, StringComparison.Ordinal));
}
