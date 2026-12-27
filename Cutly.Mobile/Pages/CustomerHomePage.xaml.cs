using Cutly.Mobile.Pages;
using Cutly.Mobile.Services;
using Microsoft.Maui.Layouts;

namespace Cutly.Mobile.Pages;

public partial class CustomerHomePage : ContentPage
{
    private readonly SalonApiService _salonApiService;
    private List<SalonDto> _salons = new();
    private readonly FavoritesApiService _favoritesApiService;
    private readonly HashSet<int> _favoriteSalonIds = new();
    private readonly AuthApiService _authApiService;
    private readonly ServiceCategoryApiService _serviceCategoryApiService;
    private List<ServiceCategoryDto> _categories = new();
    private List<string> _userRoles = new();
    private int? _selectedCategoryId;

    public CustomerHomePage(
    SalonApiService salonApiService,
    FavoritesApiService favoritesApiService,
    AuthApiService authApiService,
    ServiceCategoryApiService serviceCategoryApiService)
    {
        InitializeComponent();

        _salonApiService = salonApiService;
        _favoritesApiService = favoritesApiService;
        _authApiService = authApiService;
        _serviceCategoryApiService = serviceCategoryApiService;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await LoadUserRolesAsync();
        await LoadCategoriesAsync();
        await LoadFavoritesAsync();
        await LoadSalonsAsync();
    }

    private async Task LoadSalonsAsync()
    {
        try
        {
            var salons = await _salonApiService.GetSalonsAsync(_selectedCategoryId);

            _salons = salons;
            UpdateSalonsHeading();
            ApplySalonFilters();
        }
        catch (HttpRequestException)
        {
            await DisplayAlert(
                "Грешка",
                "Не успяхме да заредим салоните. Провери дали API работи.",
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
    private async Task LoadCategoriesAsync()
    {
        try
        {
            _categories = await _serviceCategoryApiService
                .GetCategoriesAsync();

            DisplayCategories(_categories);
        }
        catch (HttpRequestException)
        {
            CategoriesContainer.Children.Clear();
            CategoriesContainer.Children.Add(new Label
            {
                Text = "Не успяхме да заредим категориите. Провери дали API работи.",
                FontSize = 13,
                TextColor = Colors.LightGray
            });
        }
        catch (TaskCanceledException)
        {
            CategoriesContainer.Children.Clear();
            CategoriesContainer.Children.Add(new Label
            {
                Text = "Зареждането на категориите отне твърде много време.",
                FontSize = 13,
                TextColor = Colors.LightGray
            });
        }
    }

    private void DisplayCategories(IEnumerable<ServiceCategoryDto> categories)
    {
        CategoriesContainer.Children.Clear();
        AllCategoriesButton.IsVisible = _selectedCategoryId.HasValue;

        var categoryList = categories
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .ToList();

        if (categoryList.Count == 0)
        {
            CategoriesContainer.Children.Add(new Label
            {
                Text = "Все още няма добавени категории.",
                FontSize = 13,
                TextColor = Colors.LightGray
            });

            return;
        }

        var grid = new Grid
        {
            ColumnSpacing = 10,
            RowSpacing = 10
        };

        for (int column = 0; column < 3; column++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        for (int index = 0; index < categoryList.Count; index++)
        {
            var category = categoryList[index];
            int row = index / 3;
            int column = index % 3;

            if (row >= grid.RowDefinitions.Count)
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            bool isSelected = _selectedCategoryId == category.Id;
            var foregroundColor = isSelected
                ? Color.FromArgb("#111111")
                : Colors.White;

            var icon = new Label
            {
                Text = string.IsNullOrWhiteSpace(category.Icon)
                    ? "✦"
                    : category.Icon,
                FontSize = 25,
                TextColor = foregroundColor,
                HorizontalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center
            };

            var name = new Label
            {
                Text = category.Name,
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = foregroundColor,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 2
            };

            var content = new VerticalStackLayout
            {
                Spacing = 7,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Center,
                Children = { icon, name }
            };

            var card = new Border
            {
                BackgroundColor = isSelected
                    ? Color.FromArgb("#F2F2F2")
                    : Color.FromArgb("#1B1B1B"),
                Stroke = isSelected
                    ? Color.FromArgb("#F2F2F2")
                    : Color.FromArgb("#333333"),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
                {
                    CornerRadius = 14
                },
                Padding = new Thickness(5, 14),
                MinimumHeightRequest = 94,
                HorizontalOptions = LayoutOptions.Fill,
                Content = content
            };

            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += async (_, _) =>
                await OnCategoryTappedAsync(category);

            card.GestureRecognizers.Add(tapGesture);
            grid.Add(card, column, row);
        }

        CategoriesContainer.Children.Add(grid);
    }

    private async Task OnCategoryTappedAsync(ServiceCategoryDto category)
    {
        // Повторно натискане на избраната категория премахва филтъра.
        _selectedCategoryId = _selectedCategoryId == category.Id
            ? null
            : category.Id;

        DisplayCategories(_categories);
        UpdateSalonsHeading();
        await LoadSalonsAsync();
    }

    private async void OnAllCategoriesClicked(object sender, EventArgs e)
    {
        _selectedCategoryId = null;

        DisplayCategories(_categories);
        UpdateSalonsHeading();
        await LoadSalonsAsync();
    }

    private void UpdateSalonsHeading()
    {
        var selectedCategory = _selectedCategoryId.HasValue
            ? _categories.FirstOrDefault(c => c.Id == _selectedCategoryId.Value)
            : null;

        SalonsTitleLabel.Text = selectedCategory is null
            ? "Популярни салони"
            : $"Салони: {selectedCategory.Name}";

        NoResultsLabel.Text = selectedCategory is null
            ? "Не намерихме салони, отговарящи на търсенето."
            : $"Няма салони, предлагащи услуги в категория „{selectedCategory.Name}“.";

        AllCategoriesButton.IsVisible = selectedCategory is not null;
    }

    private async Task LoadFavoritesAsync()
    {
        try
        {
            var favorites = await _favoritesApiService
                .GetFavoriteSalonsAsync();

            _favoriteSalonIds.Clear();

            foreach (var salon in favorites)
                _favoriteSalonIds.Add(salon.Id);
        }
        catch (UnauthorizedAccessException)
        {
            // Потребителят не е влязъл или няма токен.
        }
        catch (HttpRequestException)
        {
            await DisplayAlert(
                "Грешка",
                "Не успяхме да заредим любимите салони.",
                "OK");
        }
    }

    private void OnSearchTextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        ApplySalonFilters();
    }

    private void ApplySalonFilters()
    {
        var query = SearchEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(query))
        {
            UpdateNoResultsMessage(isSearching: false);
            DisplaySalons(_salons);
            return;
        }

        UpdateNoResultsMessage(isSearching: true);

        var searchTerms = query.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries);

        var filteredSalons = _salons.Where(salon =>
        {
            var searchableText = string.Join(" ",
                salon.Name,
                salon.Description,
                salon.City,
                salon.Address,
                string.Join(" ", salon.Subcategories ?? new List<string>()));

            return searchTerms.All(term =>
                searchableText.Contains(
                    term,
                    StringComparison.OrdinalIgnoreCase));
        }).ToList();

        DisplaySalons(filteredSalons);
    }

    private void UpdateNoResultsMessage(bool isSearching)
    {
        if (isSearching)
        {
            NoResultsLabel.Text =
                "Не намерихме салони, отговарящи на търсенето.";
            return;
        }

        var selectedCategory = _selectedCategoryId.HasValue
            ? _categories.FirstOrDefault(c => c.Id == _selectedCategoryId.Value)
            : null;

        NoResultsLabel.Text = selectedCategory is null
            ? "Все още няма налични салони."
            : $"Няма салони, предлагащи услуги в категория „{selectedCategory.Name}“.";
    }

    private void DisplaySalons(IEnumerable<SalonDto> salons)
    {
        var salonList = salons.ToList();

        SalonsContainer.Children.Clear();

        NoResultsLabel.IsVisible = salonList.Count == 0;

        foreach (var salon in salonList)
        {
            var salonImage = new Image
            {
                Source = string.IsNullOrWhiteSpace(salon.ImageUrl)
                    ? "barber_welcome.jpg"
                    : salon.ImageUrl,
                Aspect = Aspect.AspectFill,
                HeightRequest = 150
            };

            var name = new Label
            {
                Text = salon.Name,
                FontSize = 17,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White
            };

            var location = new Label
            {
                Text = string.Join(
                    ", ",
                    new[] { salon.City, salon.Address }
                        .Where(value =>
                            !string.IsNullOrWhiteSpace(value))),
                FontSize = 13,
                TextColor = Colors.LightGray
            };

            var rating = new Label
            {
                Text = salon.AverageRating.HasValue
                  ? $"★ {salon.AverageRating.Value:F1} ({salon.ReviewCount} отзива)"
                  : "☆ Все още няма оценки",
                FontSize = 12,
                TextColor = salon.AverageRating.HasValue
                 ? Color.FromArgb("#F5C542")
                 : Colors.LightGray
            };

            var description = new Label
            {
                Text = salon.Description ?? string.Empty,
                FontSize = 13,
                TextColor = Colors.LightGray,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 2
            };

            var details = new VerticalStackLayout
            {
                Padding = new Thickness(14, 12),
                Spacing = 5
            };

            details.Children.Add(name);
            details.Children.Add(location);

            if (!string.IsNullOrWhiteSpace(salon.Description))
                details.Children.Add(description);

            var subcategoryNames = (salon.Subcategories ?? new List<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name)
                .ToList();

            if (subcategoryNames.Count > 0)
            {
                var servicesLabel = new Label
                {
                    Text = "Предлагани услуги",
                    FontSize = 11,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#BBBBBB"),
                    Margin = new Thickness(0, 5, 0, 0)
                };

                var subcategoryLayout = new FlexLayout
                {
                    Direction = FlexDirection.Row,
                    Wrap = FlexWrap.Wrap,
                    JustifyContent = FlexJustify.Start,
                    AlignItems = FlexAlignItems.Start,
                    Margin = new Thickness(0, 2, 0, 2)
                };

                foreach (var subcategoryName in subcategoryNames)
                {
                    var chip = new Border
                    {
                        BackgroundColor = Color.FromArgb("#292929"),
                        Stroke = Color.FromArgb("#444444"),
                        StrokeThickness = 1,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
                        {
                            CornerRadius = 10
                        },
                        Padding = new Thickness(9, 5),
                        Margin = new Thickness(0, 0, 6, 6),
                        Content = new Label
                        {
                            Text = subcategoryName,
                            FontSize = 10,
                            TextColor = Color.FromArgb("#E0E0E0")
                        }
                    };

                    subcategoryLayout.Children.Add(chip);
                }

                details.Children.Add(servicesLabel);
                details.Children.Add(subcategoryLayout);
            }

            details.Children.Add(rating);

            var favoriteButton = new Button
            {
                Text = _favoriteSalonIds.Contains(salon.Id) ? "♥" : "♡",
                FontSize = 25,
                TextColor = Color.FromArgb("#F04452"),
                BackgroundColor = Color.FromArgb("#99000000"),
                WidthRequest = 48,
                HeightRequest = 48,
                CornerRadius = 24,
                Padding = 0,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,
                Margin = new Thickness(10)
            };

            favoriteButton.Clicked += async (_, _) =>
            {
                await ToggleFavoriteAsync(salon, favoriteButton);
            };

            var imageContainer = new Grid
            {
                HeightRequest = 150
            };

            imageContainer.Children.Add(salonImage);
            imageContainer.Children.Add(favoriteButton);

            var cardContent = new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    imageContainer,
                    details
                }
            };

            var card = new Border
            {
                Stroke = Color.FromArgb("#343434"),
                StrokeThickness = 1,
                BackgroundColor = Color.FromArgb("#1B1B1B"),
                Padding = 0,
                Margin = new Thickness(0, 0, 0, 12),
                StrokeShape =
                    new Microsoft.Maui.Controls.Shapes.RoundRectangle
                    {
                        CornerRadius = 14
                    },
                Content = cardContent
            };

            var tapGesture = new TapGestureRecognizer();

            tapGesture.Tapped += async (_, _) =>
            {
                await Shell.Current.GoToAsync(
                    $"{nameof(SalonDetailsPage)}?Id={salon.Id}");
            };

            card.GestureRecognizers.Add(tapGesture);
            SalonsContainer.Children.Add(card);
        }
    }

    private async void OnFavoritesButtonClicked(
    object sender,
    EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(FavoritesPage));
    }

    private async void OnAppointmentsClicked(
     object sender,
     EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(MyAppointmentsPage));
    }

    private async Task ToggleFavoriteAsync(
        SalonDto salon,
        Button favoriteButton)
    {
        try
        {
            bool isFavorite = _favoriteSalonIds.Contains(salon.Id);

            bool success;

            if (isFavorite)
            {
                success = await _favoritesApiService
                    .RemoveFavoriteSalonAsync(salon.Id);
            }
            else
            {
                success = await _favoritesApiService
                    .AddFavoriteSalonAsync(salon.Id);
            }

            if (!success)
            {
                await DisplayAlert(
                    "Грешка",
                    "Не успяхме да променим любимите салони.",
                    "OK");

                return;
            }

            if (isFavorite)
                _favoriteSalonIds.Remove(salon.Id);
            else
                _favoriteSalonIds.Add(salon.Id);

            favoriteButton.Text =
                _favoriteSalonIds.Contains(salon.Id) ? "♥" : "♡";
        }
        catch (UnauthorizedAccessException)
        {
            await DisplayAlert(
                "Необходим е вход",
                "Влез в профила си, за да добавяш любими салони.",
                "OK");
        }
        catch (HttpRequestException)
        {
            await DisplayAlert(
                "Грешка",
                "Провери интернет връзката и опитай отново.",
                "OK");
        }
    }


    private async Task LoadUserRolesAsync()
    {
        _userRoles = await _authApiService.GetUserRolesAsync();

        BuildBottomNavigation();
    }

    private void BuildBottomNavigation()
    {
        BottomNavigation.Children.Clear();
        BottomNavigation.ColumnDefinitions.Clear();

        bool isBusinessOwner = _userRoles.Contains(
            "BusinessOwner",
            StringComparer.OrdinalIgnoreCase);

        bool isEmployee = _userRoles.Contains(
            "Employee",
            StringComparer.OrdinalIgnoreCase);

        var items = new List<(string Icon, string Title, string Action)>();

        if (isBusinessOwner)
        {
            items.Add(("▦", "Табло", "dashboard"));
            items.Add(("▣", "Резервации", "management"));
            items.Add(("▦", "Моят график", "schedule"));
            items.Add(("▤", "Салони", "salons"));
        }
        else if (isEmployee)
        {
            items.Add(("⌂", "Начало", "home"));
            items.Add(("▦", "Моят график", "schedule"));
            items.Add(("▣", "Резервации", "management"));
        }
        else
        {
            items.Add(("⌂", "Начало", "home"));
            items.Add(("▣", "Часове", "appointments"));
            items.Add(("♡", "Любими", "favorites"));
        }

        // Разпределяме бутоните равномерно по цялата ширина.
        foreach (var item in items)
        {
            BottomNavigation.ColumnDefinitions.Add(
                new ColumnDefinition(GridLength.Star));
        }

        // Създаваме бутоните в правилния ред.
        for (int i = 0; i < items.Count; i++)
        {
            AddNavigationItem(
                items[i].Icon,
                items[i].Title,
                i,
                items[i].Action);
        }
    }



    private void AddNavigationItem(
        string icon,
        string title,
        int column,
        string action)
    {
        var iconLabel = new Label
        {
            Text = icon,
            FontSize = 22,
            TextColor = Colors.White,
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var titleLabel = new Label
        {
            Text = title,
            FontSize = 10,
            TextColor = Color.FromArgb("#AAAAAA"),
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center
        };

        var content = new VerticalStackLayout
        {
            Spacing = 4,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { iconLabel, titleLabel }
        };

        var itemGrid = new Grid
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };

        itemGrid.Children.Add(content);

        var button = new Button
        {
            BackgroundColor = Colors.Transparent,
            Text = string.Empty,
            Padding = 0,
            Margin = 0,
            BorderWidth = 0,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };

        button.Clicked += async (_, _) =>
            await NavigateFromBottomNavigationAsync(action);

        itemGrid.Children.Add(button);

        BottomNavigation.Add(itemGrid, column, 0);
    }


    private async Task NavigateFromBottomNavigationAsync(string action)
    {
        switch (action)
        {
            case "home":
                break;

            case "dashboard":
                await Shell.Current.GoToAsync(
                    nameof(BusinessDashboardPage));
                break;

            case "appointments":
                await Shell.Current.GoToAsync(
                    nameof(MyAppointmentsPage));
                break;

            case "favorites":
                await Shell.Current.GoToAsync(
                    nameof(FavoritesPage));
                break;

            case "management":
                await Shell.Current.GoToAsync(
                    nameof(BusinessAppointmentsPage));
                break;

            case "schedule":
                await Shell.Current.GoToAsync(
                    nameof(MySchedulePage));
                break;

            case "salons":
                await DisplayAlert(
                    "Моите салони",
                    "Управлението на салоните ще бъде добавено в следващия етап.",
                    "OK");
                break;
        }
    }

}
