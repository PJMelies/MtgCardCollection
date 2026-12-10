using Microsoft.EntityFrameworkCore;
using MtgCardCollection.Core.Accounts;
using MtgCardCollection.Infrastructure.Accounts;

namespace MtgCardCollection.IntegrationTests;

public class UserAccountServiceTests(SqlServerFixture db) : DatabaseTest(db)
{
    [Fact]
    public async Task First_sign_in_creates_user_and_login()
    {
        var service = new UserAccountService(Db, TimeProvider.System);

        var id = await service.SignInExternalAsync(new ExternalLogin("Google", "sub-1", "me@example.com", "Me"), CancellationToken.None);

        await using var ctx = Db.CreateDbContext();
        var user = await ctx.Users.Include(u => u.Logins).SingleAsync(u => u.Id == id);
        Assert.Equal("me@example.com", user.Email);
        Assert.Equal(DateTimeKind.Utc, user.CreatedUtc.Kind);
        var login = Assert.Single(user.Logins);
        Assert.Equal(("Google", "sub-1"), (login.Provider, login.ProviderKey));
    }

    [Fact]
    public async Task Repeat_sign_in_reuses_user_keyed_by_provider_key_not_email()
    {
        var service = new UserAccountService(Db, TimeProvider.System);

        var first = await service.SignInExternalAsync(new ExternalLogin("Google", "sub-1", "old@example.com", "Me"), CancellationToken.None);
        var second = await service.SignInExternalAsync(new ExternalLogin("Google", "sub-1", "new@example.com", "Me Too"), CancellationToken.None);
        var other = await service.SignInExternalAsync(new ExternalLogin("Google", "sub-2", "new@example.com", "Someone"), CancellationToken.None);

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
        await using var ctx = Db.CreateDbContext();
        var user = await ctx.Users.SingleAsync(u => u.Id == first);
        Assert.Equal("new@example.com", user.Email);
        Assert.Equal("Me Too", user.DisplayName);
    }
}
