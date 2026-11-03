namespace OutsourceCrm.Api.Infrastructure;

public sealed class AppOptions
{
    public const string Section = "App";

    /// <summary>The browser-facing origin, e.g. https://crm.example.com. Links the API hands out (invitations) start with it.</summary>
    public string? PublicUrl { get; set; }

    /// <summary>
    /// The configured origin, else the browser's own Origin header (in development the Vite proxy
    /// rewrites Host to the API's), else the request's host.
    /// </summary>
    public string PublicOrigin(HttpRequest request) =>
        PublicUrl?.TrimEnd('/')
        ?? (request.Headers.Origin.FirstOrDefault() is { Length: > 0 } origin ? origin : $"{request.Scheme}://{request.Host}");
}
