using BusinessEntity = Cutly.API.Models.Business.Business;

namespace Cutly.API.Models.Salon;

public class ServiceCategory
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Icon { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<ServiceSubcategory> Subcategories { get; set; }
        = new List<ServiceSubcategory>();

    public ICollection<Service> Services { get; set; }
        = new List<Service>();

    public ICollection<BusinessEntity> Businesses { get; set; }
    = new List<BusinessEntity>();
}
