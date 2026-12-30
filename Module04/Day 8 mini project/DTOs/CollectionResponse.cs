namespace AddisEats.Api.DTOs;
public record CollectionResponse<T>(IReadOnlyList<T> Items, int Page, int Limit, int TotalCount, int TotalPages) {
 public static CollectionResponse<T> Create(IReadOnlyList<T> items, int page, int limit, int totalCount) =>
  new(items, page, limit, totalCount, totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)limit));
}
