using MtgCardCollection.Web.Auth;

namespace MtgCardCollection.Tests.Auth;

public class AllowedEmailPolicyTests
{
    private static readonly string[] Allowed = ["me@example.com"];

    [Theory]
    [InlineData("me@example.com")]
    [InlineData("ME@Example.COM")]
    public void Allows_verified_listed_email(string email) =>
        Assert.True(AllowedEmailPolicy.IsAllowed(email, emailVerified: true, Allowed));

    [Fact]
    public void Rejects_unverified_email() =>
        Assert.False(AllowedEmailPolicy.IsAllowed("me@example.com", emailVerified: false, Allowed));

    [Theory]
    [InlineData("someone@example.com")]
    [InlineData("")]
    [InlineData(null)]
    public void Rejects_unlisted_or_missing_email(string? email) =>
        Assert.False(AllowedEmailPolicy.IsAllowed(email, emailVerified: true, Allowed));

    [Fact]
    public void Rejects_everyone_when_list_is_empty() =>
        Assert.False(AllowedEmailPolicy.IsAllowed("me@example.com", emailVerified: true, []));
}
