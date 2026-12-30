using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IRestaurantService
{
    IReadOnlyList<Restaurant> Search(string? area, int page, int limit);
    Restaurant? GetById(int id);

    // null = restaurant not found; an empty list = restaurant exists but has no menu.
    IReadOnlyList<MenuItem>? GetMenuByRestaurantId(int restaurantId);
}
