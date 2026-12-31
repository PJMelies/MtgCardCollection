# CLAUDE.md — MtgCardCollection

Personal Magic: The Gathering collection organizer. Sign in with Google → see my collection → search Scryfall → add specific printings to my collection.

## Status
The **v1 features** are built (collection grid with edit and remove, search and add), and so are **Decks**. Nothing is deployed yet.

Domain terms (Card, Printing, Copy, Collection Entry…) are defined in `GLOSSARY.md`. Use them in code and UI.

## Working with me
- I'm a senior .NET / SQL Server developer. Be concise and skip the basics. Do explain Blazor-specific choices briefly when they aren't obvious.
- Ask before: adding a NuGet package, changing anything in **Stack**, changing the schema beyond the current task, or touching any non-local database.
- Before you rely on a Scryfall field or behavior, check the Scryfall docs (https://scryfall.com/docs/api). Don't guess field names or shapes from memory.

## Stack (decided — ask before changing)
- **.NET 10 (LTS)**, C# 14, `net10.0` everywhere. Pin the SDK in `global.json`.
- **Blazor Web App, Interactive Server render mode, global interactivity.** No WebAssembly/Auto and no `.Client` project.
- **EF Core 10 code-first + migrations** on SQL Server: a locally installed instance in dev, Azure SQL later.
- **Auth:** cookie auth + Google (`Microsoft.AspNetCore.Authentication.Google`). **No ASP.NET Core Identity**, no local passwords and no Identity UI scaffolding.
- **Card data:** Scryfall REST API, cached in our own DB.
- **UI:** the Bootstrap that ships with the template, plus `QuickGrid` for tables. Don't add component libraries (MudBlazor, Radzen, etc.).
- **Tests:** xUnit and bUnit. Use plain `Assert` and don't add FluentAssertions, whose license changed.
- **Eventual hosting:** Azure App Service + Azure SQL (not set up yet).

## Layout
```
MtgCardCollection.slnx               # .NET 10 `dotnet new sln` creates .slnx
GLOSSARY.md                          # domain terms
global.json
Directory.Build.props                # net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors
Directory.Packages.props             # central package management, all versions live here
nuget.config                         # nuget.org only (central package management errors on multiple feeds)
dotnet-tools.json                    # local tools (dotnet-ef)
src/
  MtgCardCollection.Web/             # Blazor app: Program.cs, Components/, Auth/ (endpoints, Google handler, allowlist)
  MtgCardCollection.Core/            # Entities/, Accounts/, Scryfall/ (interfaces); business logic (no EF/HTTP refs)
  MtgCardCollection.Infrastructure/  # Persistence/ (AppDbContext, Configurations/, Migrations/), Accounts/, Scryfall/ (client, DTOs, rate limiter)
tests/
  MtgCardCollection.Tests/           # unit + bUnit; Scryfall JSON fixtures in Fixtures/Scryfall/
  MtgCardCollection.IntegrationTests/# EF against a real local SQL Server test DB
```
References: Web → Core and Infrastructure; Infrastructure → Core; Core → nothing.

## Commands (run from repo root)
```
dotnet build
dotnet test
dotnet watch --project src/MtgCardCollection.Web
dotnet format

# EF (dotnet-ef is a local tool: dotnet tool restore)
dotnet ef migrations add <Name> --project src/MtgCardCollection.Infrastructure --startup-project src/MtgCardCollection.Web
dotnet ef database update      --project src/MtgCardCollection.Infrastructure --startup-project src/MtgCardCollection.Web
dotnet ef migrations script --idempotent --project src/MtgCardCollection.Infrastructure --startup-project src/MtgCardCollection.Web -o artifacts/migrate.sql
```
A task isn't done until `dotnet build` (warnings are errors) and `dotnet test` both pass.

## Scaffolding (first session only)
1. `dotnet --list-sdks`: if there's no 10.0.x SDK, stop and tell me.
2. `dotnet new globaljson --sdk-version <installed 10.0.x> --roll-forward latestFeature`
3. `dotnet new sln -n MtgCardCollection`
4. `dotnet new blazor -n MtgCardCollection.Web -o src/MtgCardCollection.Web -int Server --all-interactive`. Keep the sample pages for the Bootstrap layout, then delete Counter/Weather.
5. Add classlibs for Core and Infrastructure plus two xunit projects, add them all to the solution and set up the project references above.
6. Add `Directory.Build.props` and `Directory.Packages.props`, then run `dotnet tool install --local dotnet-ef`.
7. Wire up auth, the DbContext factory and the Scryfall client, then create the `InitialCreate` migration.

## v1 features
- `/` home (anonymous, static SSR): short intro. A **Log in** button when signed out, a **Collection** button when signed in.
- `/login` (anonymous): one button per registered external provider (only Google today). Sign-in returns to `/`, or to the protected page that sent you to `/login`.
- `/collection` collection page (authorized):
  - A QuickGrid of my entries showing thumbnail, name, set, collector #, finish, condition, language, quantity and date added.
  - 25 rows per page. Default sort is newest first by `CreatedUtc`. Name, set, condition and quantity are sortable: set uses binder order (`CollectorNumberSort`, then `CollectorNumber`), condition runs NM → DMG.
  - One filter box: part of the card name, part of the set name, or the exact set code.
  - Totals above the grid, following the filter: "1,204 copies · 873 printings".
  - +/- applies immediately. Remove, and − at quantity 1, ask for confirmation inline in the row (no modal).
  - Edit finish (only the printing's finishes), condition and language, for all or some of an entry's copies ("Apply to [4] of 4", default all). Changing some splits the entry. A match with an existing entry merges automatically with a message, and the existing entry keeps its `CreatedUtc`. The printing can't be changed: remove and re-add.
- Search panel above the grid, always visible:
  - Typing shows name autocomplete. Picking a name lists its printings (set, collector #, image), newest first, with a set filter.
  - Paper printings only. No tokens, emblems or other extras in v1.
  - Then I choose finish (only the printing's available finishes), condition (default NM), language (default: the printing's own) and quantity (default 1), and click **Add**.
  - Languages offered: en, es, fr, de, it, pt, ja, ko, ru, zhs, zht, plus the printing's own if it's another one.
  - After adding: show "Added 1× … (now 3)", clear and refocus the search, keep the condition, reset the rest.
- Sign out.

## Decks
- `/decks` (authorized): upload an MTGO `.txt` file with a format (Vintage, Legacy, Premodern) and a name (unique per user). Decks are listed by format.
- A deck that fails any check isn't saved, and every problem is listed: unreadable lines, unknown cards, main deck under 60, sideboard over 15, more than 4 of a card (basic lands and cards whose text allows more are exempt), banned or out-of-format cards, Vintage restricted over 1. Cards don't need to be in the collection.
- Sideboard delimiters: a `SIDEBOARD` or `SB` line (any case, colon optional) or a blank line. `SB: 4 Name` also works.
- `/decks/{id}`: text list (Creatures, Spells, Lands, Sideboard), rename, delete (inline confirm), and **Check legality**, which refreshes card data older than 24h and saves the result. Cards and format can't be edited.
- Rules and parsing are in `Core/Decks`; card legality comes from Scryfall.

## Configuration & secrets
- Never commit secrets. In dev, use `dotnet user-secrets` on the Web project; in Azure, use App Service settings or Key Vault.
- Keys:
  - `Authentication:Google:ClientId`, `Authentication:Google:ClientSecret`: user-secrets
  - `Authentication:AllowedEmails` (string array): user-secrets, to keep my email out of the repo
  - `ConnectionStrings:Collection`: in `appsettings.Development.json`. Windows auth means no secret is involved:
    `Server=localhost;Database=MtgCardCollection;Trusted_Connection=True;TrustServerCertificate=True`
    (Use `.\SQLEXPRESS` for a named Express instance. `TrustServerCertificate` is needed because SqlClient encrypts by default.)
  - `Scryfall:UserAgent`: in `appsettings.json`, e.g. `MtgCardCollection/0.1`
- Google Cloud console: the authorized redirect URI is `https://localhost:<port>/signin-google`. The prod URI gets added at deployment. Step-by-step: `docs/google-sign-in.md`.
- Google is registered only when both of its keys are set; otherwise the app logs a warning and `/login` shows no providers.

## Authentication & authorization
- The default scheme (including challenge) is Cookies, with `LoginPath = "/login"`, so an anonymous hit on a protected page lands on `/login`. Google is challenged only explicitly, by `GET /account/login`. (If Google were the default challenge scheme, protected pages would skip `/login` and bounce straight to Google.)
- Login and logout are **minimal API endpoints**, not Blazor routes:
  - `GET /account/login?provider=Google&returnUrl=` issues that provider's challenge. Accept only registered remote schemes and local return URLs, to prevent open redirects.
  - `POST /account/logout` (antiforgery) signs out and redirects to `/`.
  - Reach them with a full page load: a plain link/form with `data-enhance-nav="false"`, or `NavigationManager.NavigateTo(url, forceLoad: true)`.
- **Allowlist**, enforced server-side in the Google handler's `OnCreatingTicket`. Reject (fail → access-denied page) unless the email is in `Authentication:AllowedEmails` (case-insensitive) and Google marks it verified (see `context.User`, the userinfo JSON). Hiding UI is not a security boundary.
- On a successful sign-in, upsert `AppUser` + `UserLogin` keyed by (Provider = "Google", ProviderKey = the `NameIdentifier`/`sub` claim). Never key users by email. Add our internal user id to the cookie as a claim (`mtg:user_id`) so components don't need a DB lookup.
- `Components/Pages/_Imports.razor` carries `@attribute [Authorize]`. The home, login, access-denied, error and not-found pages are `[AllowAnonymous]` **and** static SSR via `[ExcludeFromInteractiveRouting]`, with `App.razor` picking the render mode via `HttpContext.AcceptsInteractiveRouting()`. Anonymous users never need a circuit.
- Call `AddCascadingAuthenticationState()` and use `AuthorizeRouteView` with a redirect-to-login for unauthorized users.

## Data model (initial)
EF configuration goes in `IEntityTypeConfiguration<T>` classes in Infrastructure, with no data annotations on Core entities. Store enums as strings (`HasConversion<string>()`). Timestamps are UTC `datetime2`, with columns named `*Utc`.

- **AppUser**: Id (int identity), Email, DisplayName, CreatedUtc, LastLoginUtc.
- **UserLogin**: Id, UserId → AppUser, Provider, ProviderKey. Unique (Provider, ProviderKey). This supports more providers later.
- **Printing**: local cache of one Scryfall *printing*.
  - Columns:
    - ScryfallId (uniqueidentifier, PK, Scryfall `id`)
    - OracleId (uniqueidentifier, nullable: reversible cards carry it on their faces only)
    - Name, SetCode, SetName
    - CollectorNumber (**nvarchar, not int**: "123a", "★" exist)
    - CollectorNumberSort (int, nullable, persisted computed column: the last run of digits in CollectorNumber)
    - Lang, Rarity, TypeLine, ManaCost
    - Finishes (from Scryfall `finishes`)
    - ImageSmallUri, ImageNormalUri (front face for multi-faced cards)
    - ScryfallUri
    - RawJson (nvarchar(max), the full card object, for future fields like prices)
    - SyncedUtc
  - Index on OracleId, and on (SetCode, CollectorNumber).
- **CollectionEntry**:
  - Columns:
    - Id, UserId → AppUser, ScryfallId → Printing
    - Finish (Nonfoil | Foil | Etched)
    - Condition (NM | LP | MP | HP | DMG)
    - Language (Scryfall `lang` codes: `en`, `ja`, `de`…; default `en`)
    - Quantity (int, CHECK > 0)
    - CreatedUtc, UpdatedUtc
  - **Unique (UserId, ScryfallId, Finish, Condition, Language)**. Adding an existing combination increments Quantity, and dropping to 0 deletes the row.
  - Finish must be one of the printing's `Finishes`, validated in the service.
  - Language lives on the entry, separate from the printing, because Scryfall's coverage of foreign-language printings is incomplete. Reference the printing that exists (usually English) and record the language I own.
- **Card**: local cache of one card, keyed by Scryfall `oracle_id`: name, front-face name (the lookup key), type line, mana cost, oracle text, Vintage/Legacy/Premodern legality, SyncedUtc.
- **Deck**: Id, UserId → AppUser, Name (unique per user), Format, CreatedUtc, UpdatedUtc, LegalityCheckedUtc, LegalityProblems (null = legal).
- **DeckCard**: DeckId, OracleId → Card, Section (Main | Sideboard), Quantity, PreferredScryfallId → Printing (nullable, not used yet).
- Every collection or deck read or write is scoped to the current user's id **from the auth cookie**, never from component parameters or the query string.

## Scryfall rules (from scryfall.com/docs/api)
- Base URL `https://api.scryfall.com`, HTTPS only.
- **Required headers on every request:**
  - `User-Agent` set to our app name/version from config (don't leave it to the HTTP library)
  - `Accept: application/json;q=0.9,*/*;q=0.8`
- **Rate limit:** all calls go through one typed `ScryfallClient` (`AddHttpClient`).
  - It enforces ≥100 ms between requests app-wide (a singleton limiter) and backs off on HTTP 429. Overloading the API can get our IP banned.
  - `/cards/search`, `/cards/named`, `/cards/random` and `/cards/collection` are limited to 2/s (≥500 ms), which `ScryfallRateLimiter` enforces too. A 429 locks us out for 30 s, so the limiter pauses all requests for that long (or `Retry-After`). Re-check https://scryfall.com/docs/api/rate-limits before adding anything batch-like.
  - Image hosts (`*.scryfall.io`) aren't rate-limited, so `<img>` straight to Scryfall image URIs is fine.
- `POST /cards/collection` takes ≤75 identifiers. A `name` identifier matches only the **front face** (`Fire`, not `Fire // Ice`), ignoring accents; checked with a live request on 2026-12-30. Results keep request order, with misses listed in `not_found`.
- **Caching:** keep card data ≥24h.
  - Don't refetch a printing whose `SyncedUtc` is less than 24h old. In v1 a stored printing is refreshed only when it's added again; there is no background job.
  - Cache autocomplete and search responses in `IMemoryCache` (short TTL).
- **Search UX:**
  - Debounce input (~300 ms), minimum 2 chars.
  - `/cards/autocomplete?q=` returns up to 20 English names for suggestions.
  - On pick, call `/cards/search?q=!"<name>" game:paper&unique=prints` to list every paper printing. Extras are excluded by default. Drop any `"` inside the name (`Kongming, "Sleeping Dragon"`), or nothing matches.
  - Printings that exist only in a non-English language (e.g. `war` 97★) are included by default, so there's no need for `lang:any`. The docs don't say so; checked with a live request on 2026-12-28.
  - `/cards/search` pages at 175 results (`has_more`/`next_page`) and **returns 404 when nothing matches**. Treat that as an empty result, not an error.
- **JSON** is snake_case: use `JsonNamingPolicy.SnakeCaseLower`.
  - DTOs are records in Infrastructure, mapped to Core entities.
  - Tolerate unknown and missing fields, since many fields are absent depending on `layout`.
- **Multi-faced cards** (transform, MDFC, flip, etc.): top-level `image_uris` may be missing, with images, mana cost and text in `card_faces[]`. Always handle both shapes.
- **Images:**
  - Never crop or cover the artist/copyright line, and never distort, recolor or watermark an image.
  - If `art_crop` is used, show the artist and copyright elsewhere in the same view.
  - Default to the full `small`/`normal` images.
- **Data terms:** no paywall, don't merely repackage/proxy Scryfall data, and don't use Scryfall's name or logo in a way that implies endorsement.
- **Tests never call the live API.**
  - Use JSON fixtures in `tests/MtgCardCollection.Tests/Fixtures/Scryfall/` with a fake `HttpMessageHandler`.
  - Include fixtures for a normal card, a DFC, a card with an odd collector number, and an empty search (404).

## Blazor + EF gotchas
- Register `AddDbContextFactory<AppDbContext>` and create a short-lived context per operation (`await using var db = await factory.CreateDbContextAsync(ct);`). **Never inject `AppDbContext` into components or long-lived services.** A circuit's DI scope lives as long as the browser tab, and DbContext isn't thread-safe.
- Business logic lives in Core services (e.g. `ICollectionService.AddAsync`). Keep `.razor` files thin: no EF or HTTP calls in components.
- `HttpContext` is not available in interactive components. Use `AuthenticationState` instead and never `IHttpContextAccessor` in components.
- Prerendering runs `OnInitializedAsync` twice (prerender + interactive). Don't trigger Scryfall calls there; use `PersistentComponentState` or load on interaction.
- Give `QuickGrid` its `ItemsProvider` from a field, never a method group: each render would create a new delegate, which QuickGrid treats as a new source, so it reloads forever.
- Disable action buttons while a save is in flight, to prevent double-adds.

## Migrations
- Never edit a migration that's been committed or applied. Add a new one, named by intent (`AddCollectionEntryLanguage`, not `Update2`).
- EF scaffolds an entity/table rename as drop + create. Rewrite it by hand as renames.
- Review each generated migration for data loss (dropped or renamed columns) and point it out to me before applying.
- Run `dotnet ef database update` **only against the local dev DB**. Azure gets reviewed idempotent scripts. Never use `EnsureCreated()`.

## Code conventions
- File-scoped namespaces, nullable enabled, warnings as errors.
- Async all the way, passing a `CancellationToken` through.
- Records for DTOs and classes for entities. Constructor injection; primary constructors are fine.
- Package versions go in `Directory.Packages.props` only.
- Use `ILogger` with structured logging. Never log tokens, cookies or secrets.

## Testing
- Unit: Core services (add/increment/decrement/remove, finish validation, user scoping) and Scryfall DTO mapping via fixtures.
- bUnit: components with logic (search debounce, printing picker, add form).
- Integration:
  - Run against database `MtgCardCollection_Tests` on the local instance, which the test fixture creates and migrates, with data reset between tests. Override with env var `MTG_TEST_CONNECTION`; the fixture refuses any database not named `*_Tests`.
  - Don't use the EF InMemory provider: it skips unique indexes and constraints.

## Git
- Use a feature branch per task with small, focused commits. Don't push or force-push unless I ask.
- Never commit secrets, user-secrets or `*.local.json` files.

## Not yet — leave room, don't build until asked
- **Prices:** Scryfall `prices` (usd, usd_foil, usd_etched, eur, eur_foil, tix) update once a day. Refresh at most daily and value each entry by its finish. `Printing.RawJson` already holds them.
- **Deck extras:** choosing a preferred printing, card images, and which owned copies are in which deck.
- **Wishlist / trade binder:** wishlist by OracleId or a specific printing. Tradeable extras would be a quantity on CollectionEntry or a separate list; decide when we get there.
- **CSV import/export:** match on Scryfall id, or set + collector number. For bulk imports, use `/cards/collection` (≤75 identifiers per request) or Scryfall bulk data, not one call per card.
- **Azure deployment:** App Service + Azure SQL with Managed Identity (no SQL passwords), the Google secret in App Service settings or Key Vault, and the prod redirect URI added in Google's console. No IaC or CI until asked.
- **More login providers** (Microsoft, etc.): `UserLogin` already supports them.
