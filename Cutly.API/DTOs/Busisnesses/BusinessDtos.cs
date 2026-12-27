using System.ComponentModel.DataAnnotations;

namespace Cutly.API.DTOs.Businesses;

public sealed class CreateBusinessRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Phone]
    [StringLength(30)]
    public string? PhoneNumber { get; set; }

    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    public int? SubcategoryId { get; set; }
}

public sealed record BusinessResponse(
    int Id,
    string Name,
    string? Description,
    string? PhoneNumber,
    string? Email,
    int CategoryId,
    string CategoryName,
    int? SubcategoryId,
    string? SubcategoryName,
    DateTime CreatedAt,
    bool IsActive);
