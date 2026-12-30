using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.DTOs;

/// <summary>Optional filters and pagination settings for restaurant discovery.</summary>
public class RestaurantQuery
{
    /// <summary>Filter by one Addis Ababa area; example Bole.</summary>
    [StringLength(60, ErrorMessage = "Area cannot exceed 60 characters.")]
    public string? Area { get; set; }

    /// <summary>Filter by several areas; example Bole and Kazanchis.</summary>
    [MaxLength(10, ErrorMessage = "You can filter by at most 10 areas.")]
    public List<string> Areas { get; set; } = [];

    /// <summary>One-based page number; example 1.</summary>
    [Range(1, 1000000, ErrorMessage = "Page must be between 1 and 1,000,000.")]
    public int Page { get; set; } = 1;

    /// <summary>Number of restaurants per page; example 5.</summary>
    [Range(1, 50, ErrorMessage = "Limit must be between 1 and 50.")]
    public int Limit { get; set; } = 5;
}

/// <summary>Pagination settings for a restaurant menu.</summary>
public class MenuQuery
{
    /// <summary>One-based page number; example 1.</summary>
    [Range(1, 1000000, ErrorMessage = "Page must be between 1 and 1,000,000.")]
    public int Page { get; set; } = 1;

    /// <summary>Number of menu items per page; example 20.</summary>
    [Range(1, 50, ErrorMessage = "Limit must be between 1 and 50.")]
    public int Limit { get; set; } = 20;
}
