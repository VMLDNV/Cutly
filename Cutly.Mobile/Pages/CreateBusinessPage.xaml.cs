using Cutly.Mobile.Services;

namespace Cutly.Mobile.Pages;

public partial class CreateBusinessPage : ContentPage
{
    private readonly BusinessApiService _businessApiService;
    private readonly ServiceCategoryApiService _serviceCategoryApiService;
    private List<ServiceCategoryDto> _categories = new();
    private bool _isSaving;

    public CreateBusinessPage(
        BusinessApiService businessApiService,
        ServiceCategoryApiService serviceCategoryApiService)
    {
        InitializeComponent();
        _businessApiService = businessApiService;
        _serviceCategoryApiService = serviceCategoryApiService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadCategoriesAsync();
    }

    private async Task LoadCategoriesAsync()
    {
        try
        {
            _categories = await _serviceCategoryApiService.GetCategoriesAsync();
            _categories = _categories
                .Where(category => category.IsActive)
                .OrderBy(category => category.Name)
                .ToList();

            CategoryPicker.ItemsSource = _categories;
            CategoryPicker.ItemDisplayBinding = new Binding(
                nameof(ServiceCategoryDto.Name));
            CategoryPicker.SelectedIndex = -1;

            SubcategoryPicker.ItemsSource = null;
            SubcategoryPicker.IsEnabled = false;
            SubcategoryPicker.SelectedIndex = -1;
        }
        catch (UnauthorizedAccessException)
        {
            await DisplayAlert(
                "Необходим е вход",
                "Влез в профила си, за да създадеш бизнес.",
                "OK");
        }
        catch (HttpRequestException ex)
        {
            await DisplayAlert(
                "Грешка",
                $"Не успяхме да заредим категориите.\n{ex.Message}",
                "OK");
        }
        catch (TaskCanceledException)
        {
            await DisplayAlert(
                "Връзката прекъсна",
                "Зареждането на категориите отне твърде много време.",
                "OK");
        }
    }

    private void OnCategorySelectionChanged(object sender, EventArgs e)
    {
        var selectedCategory = CategoryPicker.SelectedItem as ServiceCategoryDto;

        var subcategories = selectedCategory?.Subcategories
            .Where(subcategory => subcategory.IsActive)
            .OrderBy(subcategory => subcategory.Name)
            .ToList() ?? new List<ServiceSubcategoryDto>();

        SubcategoryPicker.ItemsSource = subcategories;
        SubcategoryPicker.ItemDisplayBinding = new Binding(
            nameof(ServiceSubcategoryDto.Name));
        SubcategoryPicker.SelectedIndex = -1;
        SubcategoryPicker.IsEnabled = subcategories.Count > 0;
        SubcategoryPicker.Title = subcategories.Count > 0
            ? "Избери подкатегория (по желание)"
            : "Няма налични подкатегории";
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (_isSaving)
            return;

        var name = NameEntry.Text?.Trim();
        var selectedCategory = CategoryPicker.SelectedItem as ServiceCategoryDto;

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlert("Липсва информация", "Въведи име на бизнеса.", "OK");
            return;
        }

        if (selectedCategory is null)
        {
            await DisplayAlert("Липсва информация", "Избери категория на бизнеса.", "OK");
            return;
        }

        var selectedSubcategory = SubcategoryPicker.SelectedItem
            as ServiceSubcategoryDto;

        var request = new CreateBusinessRequestDto
        {
            Name = name,
            Description = DescriptionEditor.Text?.Trim(),
            PhoneNumber = PhoneEntry.Text?.Trim(),
            Email = EmailEntry.Text?.Trim(),
            CategoryId = selectedCategory.Id,
            SubcategoryId = selectedSubcategory?.Id
        };

        try
        {
            _isSaving = true;
            SaveButton.IsEnabled = false;
            SaveButton.Text = "Създаване...";

            var createdBusiness = await _businessApiService
                .CreateBusinessAsync(request);

            await DisplayAlert(
                "Успешно създаване",
                $"Бизнесът „{createdBusiness.Name}“ беше създаден успешно.",
                "OK");

            await Shell.Current.GoToAsync("..");
        }
        catch (UnauthorizedAccessException)
        {
            await DisplayAlert(
                "Необходим е вход",
                "Сесията ти е изтекла. Влез отново в профила си.",
                "OK");
        }
        catch (HttpRequestException ex)
        {
            await DisplayAlert(
                "Грешка при създаване",
                ex.Message,
                "OK");
        }
        catch (TaskCanceledException)
        {
            await DisplayAlert(
                "Връзката прекъсна",
                "Заявката отне твърде много време. Опитай отново.",
                "OK");
        }
        finally
        {
            _isSaving = false;
            SaveButton.IsEnabled = true;
            SaveButton.Text = "Създай бизнес";
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
