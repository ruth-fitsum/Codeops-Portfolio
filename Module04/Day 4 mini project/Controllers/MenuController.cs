using AddisEats.MenuApi.Models;
using AddisEats.MenuApi.Options;
using AddisEats.MenuApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AddisEats.MenuApi.Controllers;

[ApiController]
[Route("api/v1/menu")]
public class MenuController : ControllerBase
{
    private readonly IMenuService _menuService;
    private readonly MenuOptions _menuOptions;

    public MenuController(IMenuService menuService, IOptions<MenuOptions> menuOptions)
    {
        _menuService = menuService;
        _menuOptions = menuOptions.Value;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MenuItem>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<MenuItem>> GetAll(
        [FromQuery] string? category,
        [FromQuery] int? pageSize)
    {
        int effectivePageSize = pageSize ?? _menuOptions.DefaultPageSize;
        if (effectivePageSize <= 0)
            return BadRequest("Page size must be greater than zero.");
        return Ok(_menuService.GetAll(category, effectivePageSize));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MenuItem), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MenuItem> GetById(int id)
    {
        MenuItem? item = _menuService.GetById(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [ProducesResponseType(typeof(MenuItem), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<MenuItem> Create(CreateMenuItemRequest request)
    {
        if (request.Price <= 0m)
            return BadRequest("Menu item price must be greater than zero ETB.");

        MenuItem createdItem = _menuService.Add(request.Name, request.Category, request.Price);
        return CreatedAtAction(nameof(GetById), new { id = createdItem.Id }, createdItem);
    }
}
