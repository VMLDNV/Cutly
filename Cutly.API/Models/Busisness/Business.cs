using Cutly.API.Models.Users;
using Cutly.API.Models.Salon;

namespace Cutly.API.Models.Business;

public class Business
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Email { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public ApplicationUser Owner { get; set; } = null!;

    // Основна категория на бизнеса
    public int CategoryId { get; set; }

    public ServiceCategory Category { get; set; } = null!;

    // Незадължителна подкатегория
    public int? SubcategoryId { get; set; }

    public ServiceSubcategory? Subcategory { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;
}
