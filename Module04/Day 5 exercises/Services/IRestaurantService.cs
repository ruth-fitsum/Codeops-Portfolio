using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IRestaurantService
{
    IReadOnlyList<Restaurant> Search(string? area, int page, int limit);

    Restaurant? GetById(int id);

    // Returns null when the restaurant does not exist; an empty list when it has no menu items.
    IReadOnlyList<MenuItem>? GetMenuByRestaurantId(int restaurantId);
}
