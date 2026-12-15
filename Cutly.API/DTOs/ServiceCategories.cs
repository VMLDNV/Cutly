using System.ComponentModel.DataAnnotations;

namespace Cutly.API.DTOs.ServiceCategories;

public sealed class CreateServiceCategoryRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(100)]
    public string? Icon { get; set; }
}

public sealed class UpdateServiceCategoryRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(100)]
    public string? Icon { get; set; }

    public bool? IsActive { get; set; }
}

public sealed class CreateServiceSubcategoryRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

public sealed class UpdateServiceSubcategoryRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
}

public sealed record ServiceCategoryResponse(
    int Id,
    string Name,
    string? Description,
    string? Icon,
    bool IsActive,
    IReadOnlyList<ServiceSubcategoryResponse> Subcategories);

public sealed record ServiceSubcategoryResponse(
    int Id,
    int CategoryId,
    string Name,
    string? Description,
    bool IsActive);