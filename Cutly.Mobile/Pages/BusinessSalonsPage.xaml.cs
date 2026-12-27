using Cutly.Mobile.Services;

namespace Cutly.Mobile.Pages;

public partial class BusinessSalonsPage : ContentPage, IQueryAttributable
{
    private readonly BusinessApiService _businessApiService;

    private int _businessId;
    private string _businessName = string.Empty;

    public BusinessSalonsPage(BusinessApiService businessApiService)
    {
        InitializeComponent();
        _businessApiService = businessApiService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("BusinessId", out var id))
            _businessId = Convert.ToInt32(id);

        if (query.TryGetValue("BusinessName", out var name))
            _businessName = name?.ToString() ?? string.Empty;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        BusinessNameLabel.Text = _businessName;

        await LoadSalonsAsync();
    }

    private async Task LoadSalonsAsync()
    {
        try
        {
            var salons = await _businessApiService
                .GetBusinessSalonsAsync(_businessId);

            SalonsCollectionView.ItemsSource = salons;

            SalonCountLabel.Text = salons.Count == 1
                ? "1 обект"
                : $"{salons.Count} обекта";
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Грешка",
                $"Не успяхме да заредим обектите.\n{ex.Message}",
                "OK");
        }
    }

    private async void OnRefresh(object sender, EventArgs e)
    {
        try
        {
            await LoadSalonsAsync();
        }
        finally
        {
            SalonsRefreshView.IsRefreshing = false;
        }
    }

    private async void OnAddSalonClicked(object sender, EventArgs e)
    {
        var parameters = new Dictionary<string, object>
        {
            ["BusinessId"] = _businessId,
            ["BusinessName"] = _businessName
        };

        await Shell.Current.GoToAsync(
            nameof(CreateSalonPage),
            parameters);
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
