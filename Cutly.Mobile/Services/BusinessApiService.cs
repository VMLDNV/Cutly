using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Maui.Storage;

namespace Cutly.Mobile.Services;

public sealed class BusinessApiService
{
    private readonly HttpClient _httpClient;

    public BusinessApiService()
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

    private async Task<HttpRequestMessage> CreateRequestAsync(
        HttpMethod method,
        string endpoint)
    {
        var token = await SecureStorage.Default.GetAsync("auth_token");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Необходимо е да влезете в профила си.");
        }

        var request = new HttpRequestMessage(method, endpoint);
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    public async Task<List<BusinessDto>> GetMyBusinessesAsync()
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Get,
            "api/businesses/my");

        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response, "Не успяхме да заредим бизнесите.");

        var businesses = await response.Content
            .ReadFromJsonAsync<List<BusinessDto>>();

        return businesses ?? new List<BusinessDto>();
    }

    public async Task<BusinessDto?> GetBusinessByIdAsync(int id)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Get,
            $"api/businesses/{id}");

        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response, "Не успяхме да заредим бизнеса.");

        return await response.Content.ReadFromJsonAsync<BusinessDto>();
    }
    public async Task<List<BusinessSalonDto>> GetBusinessSalonsAsync(
    int businessId)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Get,
            $"api/salons/business/{businessId}");

        using var response = await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(
            response,
            "Не успяхме да заредим обектите.");

        var salons = await response.Content
            .ReadFromJsonAsync<List<BusinessSalonDto>>();

        return salons ?? new List<BusinessSalonDto>();
    }

    public async Task<BusinessDto> CreateBusinessAsync(
        CreateBusinessRequestDto requestData)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Post,
            "api/businesses");

        request.Content = JsonContent.Create(requestData);

        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response, "Неуспешно създаване на бизнеса.");

        var business = await response.Content.ReadFromJsonAsync<BusinessDto>();

        return business ?? throw new InvalidOperationException(
            "Сървърът не върна информация за създадения бизнес.");
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        string defaultMessage)
    {
        if (response.IsSuccessStatusCode)
            return;

        var responseBody = await response.Content.ReadAsStringAsync();
        var message = string.IsNullOrWhiteSpace(responseBody)
            ? defaultMessage
            : $"{defaultMessage}\n{responseBody}";

        throw new HttpRequestException(
            message,
            null,
            response.StatusCode);
    }

    public async Task<BusinessSalonDto> CreateSalonAsync(
    CreateSalonRequestDto requestData)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Post,
            "api/salons");

        request.Content = JsonContent.Create(requestData);

        using var response = await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(
            response,
            "Неуспешно създаване на обекта.");

        var salon = await response.Content
            .ReadFromJsonAsync<BusinessSalonDto>();

        return salon ?? throw new InvalidOperationException(
            "Сървърът не върна информация за създадения обект.");
    }
}

public sealed class CreateBusinessRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public int CategoryId { get; set; }
    public int? SubcategoryId { get; set; }
}

public sealed class BusinessDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int? SubcategoryId { get; set; }
    public string? SubcategoryName { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }

    [JsonIgnore]
    public string StatusText => IsActive ? "Активен" : "Неактивен";

    [JsonIgnore]
    public bool HasSubcategory => !string.IsNullOrWhiteSpace(SubcategoryName);
}

public sealed class BusinessSalonDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string City { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? ImageUrl { get; set; }
    public int BusinessId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}

public sealed class CreateSalonRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string City { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public int BusinessId { get; set; }
}
