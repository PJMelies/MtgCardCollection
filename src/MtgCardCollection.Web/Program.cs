using Microsoft.AspNetCore.Authentication.Cookies;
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
        // Read lazily from config so the app (and design-time EF tooling) starts without secrets present.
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
