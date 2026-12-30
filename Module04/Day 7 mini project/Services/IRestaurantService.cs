using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
namespace AddisEats.Api.Services;
public interface IRestaurantService {
 (IReadOnlyList<Restaurant> Items, int TotalCount) Search(RestaurantQuery query);
 Restaurant? GetById(int id);
 (IReadOnlyList<MenuItem> Items, int TotalCount)? GetMenuByRestaurantId(int id, int page, int limit);
}
