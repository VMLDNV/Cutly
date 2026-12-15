namespace Cutly.API.Models.Salon;

public class Service
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int CategoryId { get; set; }

    public ServiceCategory Category { get; set; } = null!;

    public int? SubcategoryId { get; set; }

    public ServiceSubcategory? Subcategory { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
