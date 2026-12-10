namespace MtgCardCollection.Core.Accounts;

public interface IUserAccountService
{
    /// <summary>
    /// Creates or updates the <c>AppUser</c> linked to <paramref name="login"/> (keyed by provider + provider key,
    /// never by email) and records the login time.
    /// </summary>
    /// <returns>The internal user id.</returns>
    Task<int> SignInExternalAsync(ExternalLogin login, CancellationToken cancellationToken);
}
