using Cutly.Mobile.Services;

namespace Cutly.Mobile.Pages;

public partial class BusinessDashboardPage : ContentPage
{
    private readonly BusinessApiService _businessApiService;

    public BusinessDashboardPage(BusinessApiService businessApiService)
    {
        InitializeComponent();
        _businessApiService = businessApiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadBusinessesAsync();
    }
    private async void OnBusinessTapped(
    object sender,
    TappedEventArgs e)
    {
        if (sender is not Border border ||
            border.BindingContext is not BusinessDto business)
        {
            return;
        }

        var parameters = new Dictionary<string, object>
        {
            ["BusinessId"] = business.Id,
            ["BusinessName"] = business.Name
        };

        await Shell.Current.GoToAsync(
            nameof(BusinessSalonsPage),
            parameters);
    }
    private async Task LoadBusinessesAsync()
    {
        try
        {
            var businesses = await _businessApiService.GetMyBusinessesAsync();
            BusinessesCollectionView.ItemsSource = businesses;
            BusinessCountLabel.Text = businesses.Count == 1
                ? "1 бизнес профил"
                : $"{businesses.Count} бизнес профила";
        }
        catch (UnauthorizedAccessException)
        {
            await DisplayAlert(
                "Необходим е вход",
                "Влез в профила си, за да управляваш бизнесите си.",
                "OK");
        }
        catch (HttpRequestException ex)
        {
            await DisplayAlert(
                "Грешка",
                $"Не успяхме да заредим бизнесите.\n{ex.Message}",
                "OK");
        }
        catch (TaskCanceledException)
        {
            await DisplayAlert(
                "Връзката прекъсна",
                "Заявката към сървъра отне твърде много време.",
                "OK");
        }
    }

    private async void OnRefresh(object sender, EventArgs e)
    {
        try
        {
            await LoadBusinessesAsync();
        }
        finally
        {
            BusinessesRefreshView.IsRefreshing = false;
        }
    }

    private async void OnAddBusinessClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateBusinessPage));
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
