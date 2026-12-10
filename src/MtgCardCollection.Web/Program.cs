using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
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
// External providers are only challenged explicitly, from GET /account/login?provider=...
var authentication = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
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
    });

// Register Google only when its secrets are present. An unconfigured Google handler throws on every request (the
// auth middleware asks each remote handler whether it owns the callback path), which would take down public pages.
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
var googleConfigured = !string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret);
if (googleConfigured)
{
    authentication.AddGoogle(GoogleDefaults.AuthenticationScheme, "Google", o =>
    {
        o.ClientId = googleClientId!;
        o.ClientSecret = googleClientSecret!;
        o.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        o.AccessDeniedPath = "/access-denied";
        o.Events.OnCreatingTicket = GoogleSignInHandler.OnCreatingTicketAsync;
        o.Events.OnRemoteFailure = GoogleSignInHandler.OnRemoteFailure;
    });
}

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

if (!googleConfigured)
{
    app.Logger.LogWarning(
        "Google sign-in is disabled: set Authentication:Google:ClientId and Authentication:Google:ClientSecret "
        + "(dotnet user-secrets in development) and restart.");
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
