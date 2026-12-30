using AddisEats.Api.DTOs;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IRestaurantService
{
    IReadOnlyList<Restaurant> Search(RestaurantQuery query);
    Restaurant? GetById(int id);
    IReadOnlyList<MenuItem>? GetMenuByRestaurantId(int restaurantId);
}
