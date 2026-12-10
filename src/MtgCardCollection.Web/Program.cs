using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using MtgCardCollection.Infrastructure;
using MtgCardCollection.Infrastructure.Scryfall;
using MtgCardCollection.Web.Auth;
using MtgCardCollection.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Collection")
        ?? throw new InvalidOperationException("Connection string 'Collection' is not configured."),
    o => builder.Configuration.GetSection(ScryfallOptions.SectionName).Bind(o));

builder.Services.Configure<AuthenticationSettings>(builder.Configuration.GetSection(AuthenticationSettings.SectionName));

// Cookies is the default (and challenge) scheme, so an anonymous request for a protected page goes to /login.
// Google is only challenged explicitly, from GET /account/login.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/login";
        o.AccessDeniedPath = "/access-denied";
        o.Cookie.Name = "mtg.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.ExpireTimeSpan = TimeSpan.FromDays(14);
        o.SlidingExpiration = true;
    })
    .AddGoogle(o =>
    {
        // Missing values are reported by the startup check below, after Build(), so `dotnet ef` still works without secrets.
        o.ClientId = builder.Configuration["Authentication:Google:ClientId"] ?? "";
        o.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"] ?? "";
        o.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        o.AccessDeniedPath = "/access-denied";
        o.Events.OnCreatingTicket = GoogleSignInHandler.OnCreatingTicketAsync;
        o.Events.OnRemoteFailure = GoogleSignInHandler.OnRemoteFailure;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

// The Google handler validates its options on the first request (the auth middleware asks every remote handler
// whether it owns the callback path), which surfaces as a cryptic per-request exception. Fail at startup instead.
// This runs after Build() because EF design-time tooling stops the app at Build() and needs no secrets.
string[] missingSecrets = [.. new[] { "Authentication:Google:ClientId", "Authentication:Google:ClientSecret" }
    .Where(key => string.IsNullOrWhiteSpace(app.Configuration[key]))];
if (missingSecrets.Length > 0)
{
    throw new InvalidOperationException(
        $"Missing configuration: {string.Join(", ", missingSecrets)}. In development, set them with "
        + "`dotnet user-secrets set <key> <value> --project src/MtgCardCollection.Web`.");
}

if (app.Services.GetRequiredService<IOptions<AuthenticationSettings>>().Value.AllowedEmails.Length == 0)
{
    app.Logger.LogWarning("Authentication:AllowedEmails is empty, so every sign-in will be rejected.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAccountEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
