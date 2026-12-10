# Setting up Google sign-in

The app signs in with Google OAuth (`Microsoft.AspNetCore.Authentication.Google`). Google needs an OAuth client
registered for the app, and the app needs that client's id and secret. Until both are set, the app runs but the
login page says no providers are configured.

## 1. Google Cloud Console

1. Go to <https://console.cloud.google.com/> and create a project (e.g. "MTG Collection"), or select an existing one.
2. Open **APIs & Services → OAuth consent screen** (now labelled **Google Auth Platform**) and select **Get started**:
   - **App name**: MTG Collection. **User support email**: your address.
   - **Audience**: **External**.
   - **Contact information**: your address. Agree to the terms and select **Create**.
3. Under **Audience**, leave the publishing status as **Testing** and add your Gmail address under **Test users**.
   While the app is in Testing, only test users can sign in, which suits a personal app. You don't need Google's
   verification.
4. Under **Data access**, no scopes need adding. The handler asks for `openid`, `profile` and `email`, which are
   non-sensitive and allowed by default.
5. Under **Clients**, select **Create client**:
   - **Application type**: Web application. **Name**: e.g. "MTG Collection (dev)".
   - **Authorized JavaScript origins**: leave empty (sign-in is server-side).
   - **Authorized redirect URIs**: `https://localhost:7243/signin-google`.
     The port must match the `https` profile in `src/MtgCardCollection.Web/Properties/launchSettings.json`.
     `/signin-google` is the handler's default callback path, and the app serves it itself; there is no page for it.
   - Select **Create**, then copy the **Client ID** and **Client secret** right away. Google may not show the
     secret again; if you lose it, add a new secret to the client.

The redirect URI is checked exactly: scheme, host, port and path must match the URI the app sends. A mismatch shows
`Error 400: redirect_uri_mismatch` on Google's page. Changes can take a few minutes to take effect.

## 2. App secrets (development)

From the repo root:

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "<client id>" --project src/MtgCardCollection.Web
dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret>" --project src/MtgCardCollection.Web
dotnet user-secrets set "Authentication:AllowedEmails:0" "<your gmail address>" --project src/MtgCardCollection.Web
```

`AllowedEmails` is an array; add more addresses as `:1`, `:2` and so on. The app rejects any Google account that
isn't listed or whose email Google hasn't verified, even after Google itself accepted the sign-in.

Restart the app after changing secrets.

## 3. Database

Sign-in writes the user to the database, so apply the migrations to the local dev database once:

```powershell
dotnet ef database update --project src/MtgCardCollection.Infrastructure --startup-project src/MtgCardCollection.Web
```

## 4. Try it

Run the Web project with the `https` profile, select **Log in**, then **Sign in with Google**. After Google, you
land back on the home page with a **Collection** button.

## Production (later)

Add the deployed `https://<host>/signin-google` to the same client's redirect URIs, or create a separate client for
production. Store its id and secret in App Service settings or Key Vault (`Authentication__Google__ClientId` and so
on), and set `Authentication__AllowedEmails__0`.
