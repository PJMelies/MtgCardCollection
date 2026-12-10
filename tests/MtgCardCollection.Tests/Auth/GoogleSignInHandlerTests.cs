using System.Text.Json;
using MtgCardCollection.Web.Auth;

namespace MtgCardCollection.Tests.Auth;

public class GoogleSignInHandlerTests
{
    [Theory]
    [InlineData("""{"email_verified":true}""", true)]
    [InlineData("""{"email_verified":"true"}""", true)]
    [InlineData("""{"email_verified":false}""", false)]
    [InlineData("""{"email":"me@example.com"}""", false)]
    public void Reads_email_verified(string userJson, bool expected)
    {
        using var doc = JsonDocument.Parse(userJson);

        Assert.Equal(expected, GoogleSignInHandler.IsEmailVerified(doc.RootElement));
    }
}
