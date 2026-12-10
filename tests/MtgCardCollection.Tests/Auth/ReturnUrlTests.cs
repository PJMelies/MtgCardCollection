using MtgCardCollection.Web.Auth;

namespace MtgCardCollection.Tests.Auth;

public class ReturnUrlTests
{
    [Theory]
    [InlineData("/", "/")]
    [InlineData("/cards?page=2", "/cards?page=2")]
    [InlineData("~/cards", "~/cards")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://evil.example/", "/")]
    [InlineData("//evil.example/", "/")]
    [InlineData("/\\evil.example/", "/")]
    [InlineData("~//evil.example/", "/")]
    [InlineData("cards", "/")]
    [InlineData("/\r\nLocation: x", "/")]
    public void Sanitize_only_allows_local_paths(string? input, string expected) =>
        Assert.Equal(expected, ReturnUrl.Sanitize(input));
}
