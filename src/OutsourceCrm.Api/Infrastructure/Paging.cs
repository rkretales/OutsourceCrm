using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OutsourceCrm.Api.Infrastructure;

/// <summary>
/// Query-string paging shared by every list of business records (SPEC §2). Bind it with <c>[AsParameters]</c>.
/// The properties are nullable so that leaving them out of the query string means "use the default".
/// </summary>
public sealed class PageRequest
{
    // Named explicitly so the OpenAPI document (and the generated client) uses the same camelCase as every other parameter.
    // Bounded so the offset (page - 1) x size always fits an int.
    [Range(1, 1_000_000)]
    [FromQuery(Name = "page")]
    public int? Page { get; set; }

    [Range(1, 100)]
    [FromQuery(Name = "pageSize")]
    public int? PageSize { get; set; }

    internal int Number => Page ?? 1;
    internal int Size => PageSize ?? 25;
}

public sealed record Paged<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public static class PagingExtensions
{
    /// <summary>Counts and fetches one page. <paramref name="query"/> must already be ordered, or pages overlap.</summary>
    public static async Task<Paged<T>> ToPagedAsync<T>(this IQueryable<T> query, PageRequest page, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page.Number - 1) * page.Size).Take(page.Size).ToListAsync(ct);
        return new Paged<T>(items, page.Number, page.Size, total);
    }
}
