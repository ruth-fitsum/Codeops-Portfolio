using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.DTOs;
public class RestaurantQuery
{
    [StringLength(60, ErrorMessage = "Area cannot exceed 60 characters.")]
    public string? Area { get; set; }
    [MaxLength(10, ErrorMessage = "You can filter by at most 10 areas.")]
    public List<string> Areas { get; set; } = [];
    [Range(1, 1000000, ErrorMessage = "Page must be between 1 and 1,000,000.")]
    public int Page { get; set; } = 1;
    [Range(1, 50, ErrorMessage = "Limit must be between 1 and 50.")]
    public int Limit { get; set; } = 5;
}
public class MenuQuery
{
    [Range(1, 1000000, ErrorMessage = "Page must be between 1 and 1,000,000.")]
    public int Page { get; set; } = 1;
    [Range(1, 50, ErrorMessage = "Limit must be between 1 and 50.")]
    public int Limit { get; set; } = 20;
}
