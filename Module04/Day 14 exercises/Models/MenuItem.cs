namespace AddisEats.Api.Models;

public sealed class MenuItem
{
    public MenuItem(int id, string name, string category, decimal price, string? photoFileName = null, string? photoOriginalName = null, string? photoContentType = null)
    {
        Id = id;
        Name = name;
        Category = category;
        Price = price;
        PhotoFileName = photoFileName;
        PhotoOriginalName = photoOriginalName;
        PhotoContentType = photoContentType;
    }

    public int Id { get; set; }
    public string Name { get; set; }
    public string Category { get; set; }
    public decimal Price { get; set; }
    public string? PhotoFileName { get; set; }
    public string? PhotoOriginalName { get; set; }
    public string? PhotoContentType { get; set; }
}
