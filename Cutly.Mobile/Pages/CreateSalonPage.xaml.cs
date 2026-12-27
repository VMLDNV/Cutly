using Cutly.Mobile.Services;

namespace Cutly.Mobile.Pages;

public partial class CreateSalonPage : ContentPage, IQueryAttributable
{
    private readonly BusinessApiService _businessApiService;

    private int _businessId;
    private string _businessName = string.Empty;

    public CreateSalonPage(BusinessApiService businessApiService)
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

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BusinessNameLabel.Text = $"Бизнес: {_businessName}";
    }

    private async void OnCreateClicked(object sender, EventArgs e)
    {
        if (_businessId <= 0)
        {
            await DisplayAlert(
                "Грешка",
                "Не е избран валиден бизнес.",
                "OK");
            return;
        }

        var name = NameEntry.Text?.Trim();
        var city = CityEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(city))
        {
            await DisplayAlert(
                "Липсва информация",
                "Името на обекта и градът са задължителни.",
                "OK");
            return;
        }

        CreateButton.IsEnabled = false;
        CreateButton.Text = "Създаване...";

        try
        {
            var request = new CreateSalonRequestDto
            {
                Name = name,
                Description = DescriptionEditor.Text?.Trim(),
                City = city,
                Address = AddressEntry.Text?.Trim(),
                PhoneNumber = PhoneEntry.Text?.Trim(),
                Email = EmailEntry.Text?.Trim(),
                BusinessId = _businessId
            };

            var salon = await _businessApiService.CreateSalonAsync(request);

            await DisplayAlert(
                "Успешно създаване",
                $"Обектът „{salon.Name}“ беше създаден успешно.",
                "OK");

            await Shell.Current.GoToAsync("..");
        }
        catch (UnauthorizedAccessException ex)
        {
            await DisplayAlert("Необходим е вход", ex.Message, "OK");
        }
        catch (HttpRequestException ex)
        {
            await DisplayAlert(
                "Грешка",
                ex.Message,
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Грешка",
                $"Възникна неочаквана грешка:\n{ex.Message}",
                "OK");
        }
        finally
        {
            CreateButton.IsEnabled = true;
            CreateButton.Text = "Създай обект";
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
