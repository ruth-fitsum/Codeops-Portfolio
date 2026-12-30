using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.DTOs;
public class RestaurantQuery
{
    [StringLength(60)] public string? Area { get; set; }
    public List<string> Areas { get; set; } = [];
    [Range(typeof(decimal), "0", "100000")] public decimal? MaxFeeEtb { get; set; }
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 50)] public int Limit { get; set; } = 5;
}
public class MenuQuery
{
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 50)] public int Limit { get; set; } = 20;
}
