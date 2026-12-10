using Microsoft.EntityFrameworkCore;
using MtgCardCollection.Core.Accounts;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Infrastructure.Persistence;

namespace MtgCardCollection.Infrastructure.Accounts;

internal sealed class UserAccountService(IDbContextFactory<AppDbContext> dbFactory, TimeProvider time)
    : IUserAccountService
{
    public async Task<int> SignInExternalAsync(ExternalLogin login, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var now = time.GetUtcNow().UtcDateTime;

        var existing = await db.UserLogins
            .Include(l => l.User)
            .SingleOrDefaultAsync(
                l => l.Provider == login.Provider && l.ProviderKey == login.ProviderKey,
                cancellationToken);

        AppUser user;
        if (existing is null)
        {
            user = new AppUser
            {
                Email = login.Email,
                DisplayName = login.DisplayName,
                CreatedUtc = now,
                LastLoginUtc = now,
            };
            user.Logins.Add(new UserLogin { Provider = login.Provider, ProviderKey = login.ProviderKey });
            db.Users.Add(user);
        }
        else
        {
            user = existing.User;
            user.Email = login.Email;
            user.DisplayName = login.DisplayName;
            user.LastLoginUtc = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        return user.Id;
    }
}
