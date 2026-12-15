using BusinessEntity = Cutly.API.Models.Business.Business;

namespace Cutly.API.Models.Salon;

public class ServiceSubcategory
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int CategoryId { get; set; }

    public ServiceCategory Category { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public ICollection<BusinessEntity> Businesses { get; set; }
    = new List<BusinessEntity>();

    public ICollection<Service> Services { get; set; }
        = new List<Service>();
}
