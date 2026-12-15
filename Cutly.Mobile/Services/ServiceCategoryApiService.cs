using System.Net.Http.Json;

namespace Cutly.Mobile.Services;

public sealed class ServiceCategoryApiService
{
    private readonly HttpClient _httpClient;

    public ServiceCategoryApiService()
    {
#if DEBUG
        var handler = new HttpClientHandler();

        handler.ServerCertificateCustomValidationCallback =
            (message, certificate, chain, errors) =>
            {
                if (certificate != null &&
                    certificate.Issuer.Contains(
                        "CN=localhost",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                return errors ==
                    System.Net.Security.SslPolicyErrors.None;
            };

        _httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://10.0.2.2:7225/")
        };
#else
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri("https://10.0.2.2:7225/")
        };
#endif
    }

    public async Task<List<ServiceCategoryDto>> GetCategoriesAsync()
    {
        using var response = await _httpClient.GetAsync(
            "api/servicecategories");

        response.EnsureSuccessStatusCode();

        var categories = await response.Content
            .ReadFromJsonAsync<List<ServiceCategoryDto>>();

        return categories ?? new List<ServiceCategoryDto>();
    }
}

public sealed class ServiceCategoryDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Icon { get; set; }

    public bool IsActive { get; set; }

    public List<ServiceSubcategoryDto> Subcategories { get; set; } = new();
}

public sealed class ServiceSubcategoryDto
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }
}
