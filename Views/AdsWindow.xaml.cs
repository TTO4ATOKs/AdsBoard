using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Client.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Client.Views;

public partial class AdsWindow : Window
{
    private const string API_URL = "http://localhost:7777/api";
    private readonly User _currentUser;
    private readonly ObservableCollection<Ad> _ads = new();
    private List<Category> _categories = new();

    public AdsWindow(User user)
    {
        InitializeComponent();
        _currentUser = user;
        AdsItemsControl.ItemsSource = _ads;

        if (_currentUser.Role == UserRole.Guest)
        {
            UserInfoText.Text = "Гость";
            AccountButton.Visibility = Visibility.Collapsed;
            CreateAdButton.Visibility = Visibility.Collapsed;
            StatisticsButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            UserInfoText.Text = $"Добро пожаловать, {_currentUser.Name} ({_currentUser.Role})";
            AccountButton.Visibility = Visibility.Visible;
            CreateAdButton.Visibility = Visibility.Visible;
            if (_currentUser.Role == UserRole.Administrator)
            {
                StatisticsButton.Visibility = Visibility.Visible;
                ManageUsersButton.Visibility = Visibility.Visible;
                ManageCategoriesButton.Visibility = Visibility.Visible;
            }
        }

        LoadCategories();
        this.Loaded += (s, e) => LoadAds();
    }

    private async void LoadCategories()
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"{API_URL}/Categories");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new CamelCasePropertyNamesContractResolver()
                };
                _categories = JsonConvert.DeserializeObject<List<Category>>(json, settings) ?? new();
            }

            CategoryComboBox.Items.Clear();
            CategoryComboBox.Items.Add(new ComboBoxItem { Content = "Все категории", IsSelected = true });
            foreach (var cat in _categories)
            {
                CategoryComboBox.Items.Add(new ComboBoxItem { Content = cat.Name, Tag = cat.Id });
            }
        }
        catch { }
    }

    private async void LoadAds()
    {
        try
        {
            var url = $"{API_URL}/Ads?";
            var paramsList = new List<string>();

            var search = SearchTextBox?.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(search))
            {
                paramsList.Add($"search={Uri.EscapeDataString(search)}");
            }

            if (CategoryComboBox?.SelectedItem is ComboBoxItem item && item.Tag is int catId)
            {
                paramsList.Add($"categoryId={catId}");
            }

            if (MinPriceTextBox != null && decimal.TryParse(MinPriceTextBox.Text, out var min))
            {
                paramsList.Add($"minPrice={min}");
            }

            if (MaxPriceTextBox != null && decimal.TryParse(MaxPriceTextBox.Text, out var max))
            {
                paramsList.Add($"maxPrice={max}");
            }

            if (SortComboBox?.SelectedItem is ComboBoxItem sortItem && sortItem.Tag is string sortTag)
            {
                var parts = sortTag.Split(',');
                if (parts.Length == 2)
                {
                    paramsList.Add($"sortBy={parts[0]}");
                    paramsList.Add($"sortOrder={parts[1]}");
                }
            }

            url += string.Join("&", paramsList);

            using var client = new HttpClient();
            var response = await client.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
                };
                var ads = JsonConvert.DeserializeObject<List<Ad>>(json, settings) ?? new();
                _ads.Clear();
                foreach (var ad in ads)
                {
                    _ads.Add(ad);
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки объявлений: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => LoadAds();
    private void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadAds();
    private void PriceFilter_TextChanged(object sender, TextChangedEventArgs e) => LoadAds();
    private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadAds();

    private void AdCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is Ad ad)
        {
            var detailWindow = new AdDetailWindow(ad, _currentUser, () => LoadAds());
            detailWindow.ShowDialog();
        }
    }

    private void AccountButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new PersonalAccountWindow(_currentUser);
        window.ShowDialog();
        if (window.UserUpdated)
        {
            UserInfoText.Text = $"Добро пожаловать, {_currentUser.Name} ({_currentUser.Role})";
            // Reload ads to show updated user information
            LoadAds();
        }
    }

    private void ManageUsersButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new AdminUsersWindow(_currentUser);
        window.ShowDialog();
        // Reload ads in case user data was changed
        LoadAds();
    }

    private void ManageCategoriesButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new AdminCategoriesWindow(_currentUser);
        window.ShowDialog();
        // Reload categories and ads in case categories were changed
        LoadCategories();
        LoadAds();
    }

    private void StatisticsButton_Click(object sender, RoutedEventArgs e)
    {
        new StatisticsWindow(_currentUser).ShowDialog();
    }

    private async void CreateAdButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateAdDialog(_categories);
        if (dialog.ShowDialog() == true)
        {
            try
            {
                using var client = new HttpClient();
                object photosList;
                if (dialog.Photos != null && dialog.Photos.Count > 0)
                {
                    photosList = dialog.Photos.Select(p => new { ImageData = p.ImageData, ImageUrl = p.ImageUrl, FileName = p.FileName }).ToList();
                }
                else
                {
                    photosList = new List<object>();
                }
                
                var request = new
                {
                    Title = dialog.Title,
                    Description = dialog.Description,
                    Cost = dialog.Cost,
                    CategoryId = dialog.CategoryId,
                    Photos = photosList
                };
                var json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{API_URL}/Ads?userId={_currentUser.Id}", content);
                var responseText = await response.Content.ReadAsStringAsync();
                
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Объявление успешно создано!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadAds();
                }
                else
                {
                    var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
                    MessageBox.Show(error?.message ?? error?.Message ?? "Не удалось создать объявление.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
