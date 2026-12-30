namespace AddisEats.Api.DTOs;

/// <summary>Standard pagination envelope returned by collection endpoints.</summary>
/// <typeparam name="T">The item DTO type.</typeparam>
/// <param name="Items">Page items; example includes Bole Sunrise Kitchen or Shiro.</param>
/// <param name="Page">Current one-based page; example 1.</param>
/// <param name="Limit">Maximum items per page; example 5.</param>
/// <param name="TotalCount">Total matching records; example 12.</param>
/// <param name="TotalPages">Total available pages; example 3.</param>
public record CollectionResponse<T>(IReadOnlyList<T> Items, int Page, int Limit, int TotalCount, int TotalPages)
{
    public static CollectionResponse<T> Create(IReadOnlyList<T> items, int page, int limit, int totalCount) =>
        new(items, page, limit, totalCount, totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)limit));
}
