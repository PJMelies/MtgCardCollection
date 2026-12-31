using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using MtgCardCollection.Core.Accounts;
using MtgCardCollection.Core.Collections;
using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Scryfall;
using MtgCardCollection.Infrastructure.Accounts;
using MtgCardCollection.Infrastructure.Collections;
using MtgCardCollection.Infrastructure.Decks;
using MtgCardCollection.Infrastructure.Persistence;
using MtgCardCollection.Infrastructure.Scryfall;

namespace MtgCardCollection.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        Action<ScryfallOptions> configureScryfall)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddMemoryCache();

        // Components and services create a short-lived context per operation; never inject AppDbContext directly.
        services.AddDbContextFactory<AppDbContext>(o => o.UseSqlServer(connectionString));

        services.AddSingleton<IUserAccountService, UserAccountService>();
        services.AddSingleton<ICollectionService, CollectionService>();
        services.AddSingleton<IDeckService, DeckService>();

        services.AddOptions<ScryfallOptions>()
            .Configure(configureScryfall)
            .Validate(o => !string.IsNullOrWhiteSpace(o.UserAgent), "Scryfall:UserAgent is required.")
            .ValidateOnStart();
        services.AddSingleton<ScryfallRateLimiter>();
        services.AddTransient<ScryfallRateLimitHandler>();
        services.AddHttpClient<IScryfallClient, ScryfallClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<ScryfallOptions>>().Value;
                client.BaseAddress = options.BaseAddress;
                client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json", 0.9));
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*", 0.8));
            })
            .AddHttpMessageHandler<ScryfallRateLimitHandler>();

        return services;
    }
}
