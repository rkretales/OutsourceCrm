# ASP.NET Core Identity issues cookies; Authentik is an optional OpenID Connect provider

The API and the React app are served from one origin. ASP.NET Core Identity owns the users and issues an HTTP-only session cookie, and every unsafe request carries an antiforgery token. Authentik is wired in as an external OpenID Connect login ("Sign in with company SSO"). The SSO account is linked to an existing staff user who has accepted their invitation, by verified email, and roles and permissions always stay in this system. Without Authentik running, local accounts (including the one-click demo sign-ins and every portal user) still work.

## Considered options

- **JWT bearer tokens in the browser**: tokens in JavaScript-readable storage are exposed to XSS, and refresh-token rotation is code we would then own.
- **Authentik as the only sign-in**: the app would not start without it, and demo sign-ins would have to pass through its login screen.
