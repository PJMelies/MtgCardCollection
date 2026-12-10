namespace MtgCardCollection.Web.Auth;

public static class ReturnUrl
{
    /// <summary>Returns <paramref name="returnUrl"/> if it's a local path, otherwise "/" (prevents open redirects).</summary>
    public static string Sanitize(string? returnUrl) => IsLocal(returnUrl) ? returnUrl! : "/";

    // Same rules as ASP.NET Core's IUrlHelper.IsLocalUrl: "/path" or "~/path", but not "//host" or "/\host".
    public static bool IsLocal(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return false;
        }

        if (url[0] == '/')
        {
            return url.Length == 1 || (url[1] != '/' && url[1] != '\\' && !HasControlChars(url));
        }

        if (url.Length > 1 && url[0] == '~' && url[1] == '/')
        {
            return url.Length == 2 || (url[2] != '/' && url[2] != '\\' && !HasControlChars(url));
        }

        return false;
    }

    private static bool HasControlChars(string url) => url.Any(char.IsControl);
}
