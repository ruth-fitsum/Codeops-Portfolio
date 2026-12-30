using AddisEats.MenuApi.Models;

namespace AddisEats.MenuApi.Services;

public interface IMenuService
{
    IReadOnlyList<MenuItem> GetAll(string? category, int pageSize);
    MenuItem? GetById(int id);
    MenuItem Add(string name, string category, decimal price);
}
