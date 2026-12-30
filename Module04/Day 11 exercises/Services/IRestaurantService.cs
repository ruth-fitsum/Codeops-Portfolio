using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
namespace AddisEats.Api.Services;
public interface IRestaurantService
{
    Result<(IReadOnlyList<Restaurant> Items, int TotalCount)> Search(RestaurantQuery query);
    Result<Restaurant> GetById(int id);
    Result<(IReadOnlyList<MenuItem> Items, int TotalCount)> GetMenuByRestaurantId(int id, int page, int limit);
}
