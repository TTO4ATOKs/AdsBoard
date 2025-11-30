using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Client.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Client.Views;

public partial class AdminCategoriesWindow : Window
{
    private const string API_URL = "http://localhost:7777/api";
    private readonly User _currentUser;
    private readonly ObservableCollection<Category> _categories = new();

    public AdminCategoriesWindow(User currentUser)
    {
        InitializeComponent();
        _currentUser = currentUser;
        CategoriesDataGrid.ItemsSource = _categories;
        LoadCategories();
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
                var categories = JsonConvert.DeserializeObject<List<Category>>(json, settings) ?? new();
                _categories.Clear();
                foreach (var category in categories)
                {
                    _categories.Add(category);
                }
            }
            else
            {
                var errorText = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Ошибка загрузки категорий: {errorText}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AddCategoryButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CategoryEditDialog();
        if (dialog.ShowDialog() == true)
        {
            CreateCategory(dialog.Name, dialog.Description);
        }
    }

    private async void CreateCategory(string name, string description)
    {
        try
        {
            using var client = new HttpClient();
            var request = new
            {
                Name = name,
                Description = description ?? ""
            };
            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{API_URL}/Categories?adminId={_currentUser.Id}", content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Категория успешно создана!", "Успех", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                LoadCategories();
            }
            else
            {
                var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
                MessageBox.Show(error?.message ?? error?.Message ?? "Не удалось создать категорию.", 
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void EditCategoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Category category)
        {
            var dialog = new CategoryEditDialog(category);
            if (dialog.ShowDialog() == true)
            {
                UpdateCategory(category.Id, dialog.Name, dialog.Description);
            }
        }
    }

    private async void UpdateCategory(int id, string name, string description)
    {
        try
        {
            using var client = new HttpClient();
            var request = new
            {
                Name = name,
                Description = description ?? ""
            };
            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PutAsync($"{API_URL}/Categories/{id}?adminId={_currentUser.Id}", content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Категория успешно обновлена!", "Успех", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                LoadCategories();
            }
            else
            {
                var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
                MessageBox.Show(error?.message ?? error?.Message ?? "Не удалось обновить категорию.", 
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void DeleteCategoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Category category)
        {
            // Check how many ads are in this category
            int adCount = 0;
            try
            {
                using var client = new HttpClient();
                var response = await client.GetAsync($"{API_URL}/Ads?categoryId={category.Id}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var settings = new JsonSerializerSettings
                    {
                        ContractResolver = new CamelCasePropertyNamesContractResolver()
                    };
                    var ads = JsonConvert.DeserializeObject<List<Ad>>(json, settings);
                    adCount = ads?.Count ?? 0;
                }
            }
            catch { }

            string message = $"Вы уверены, что хотите удалить категорию '{category.Name}'?";
            if (adCount > 0)
            {
                message += $"\n\nВНИМАНИЕ: Будет удалено {adCount} объявлений в этой категории вместе с категорией!";
            }

            var result = MessageBox.Show(
                message, 
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                DeleteCategory(category.Id);
            }
        }
    }

    private async void DeleteCategory(int id)
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.DeleteAsync($"{API_URL}/Categories/{id}?adminId={_currentUser.Id}");
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Категория успешно удалена!", "Успех", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                LoadCategories();
            }
            else
            {
                var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
                MessageBox.Show(error?.message ?? error?.Message ?? "Не удалось удалить категорию.", 
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CategoriesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Selection changed handler if needed
    }
}

