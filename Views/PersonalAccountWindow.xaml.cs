using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Client.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Client.Views;

public partial class PersonalAccountWindow : Window
{
    private const string API_URL = "http://localhost:7777/api";
    private readonly User _user;
    private readonly ObservableCollection<Ad> _myAds = new();
    public bool UserUpdated { get; private set; }

    public PersonalAccountWindow(User user)
    {
        InitializeComponent();
        _user = user;
        MyAdsItemsControl.ItemsSource = _myAds;

        LoginTextBox.Text = user.Login;
        NameTextBox.Text = user.Name;
        PhoneTextBox.Text = user.PhoneNumber;

        LoadMyAds();
    }

    private async void LoadMyAds()
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"{API_URL}/Ads/user/{_user.Id}");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new CamelCasePropertyNamesContractResolver()
                };
                var ads = JsonConvert.DeserializeObject<List<Ad>>(json, settings) ?? new();
                _myAds.Clear();
                foreach (var ad in ads)
                {
                    _myAds.Add(ad);
                }
            }
        }
        catch { }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Имя не может быть пустым", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var client = new HttpClient();
            var request = new { Name = name, PhoneNumber = PhoneTextBox.Text.Trim() };
            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PutAsync($"{API_URL}/Users/{_user.Id}", content);
            if (response.IsSuccessStatusCode)
            {
                var responseText = await response.Content.ReadAsStringAsync();
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new CamelCasePropertyNamesContractResolver()
                };
                var updated = JsonConvert.DeserializeObject<User>(responseText, settings);
                if (updated != null)
                {
                    _user.Name = updated.Name;
                    _user.PhoneNumber = updated.PhoneNumber;
                    UserUpdated = true;
                    MessageText.Text = "Изменения успешно сохранены!";
                    MessageText.Visibility = Visibility.Visible;
                    // Reload ads to show updated user information
                    LoadMyAds();
                }
            }
            else
            {
                MessageBox.Show("Не удалось обновить профиль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => Close();


    private async void EditAdButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Ad ad)
        {
            try
            {
                using var client = new HttpClient();
                var response = await client.GetAsync($"{API_URL}/Categories");
                var categories = new List<Category>();
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var settings = new JsonSerializerSettings
                    {
                        ContractResolver = new CamelCasePropertyNamesContractResolver()
                    };
                    categories = JsonConvert.DeserializeObject<List<Category>>(json, settings) ?? new();
                }

                var dialog = new CreateAdDialog(categories, ad);
                if (dialog.ShowDialog() == true)
                {
                    var request = new
                    {
                        Title = dialog.Title,
                        Description = dialog.Description,
                        Cost = dialog.Cost,
                        CategoryId = dialog.CategoryId,
                        Photos = dialog.Photos?.Select(p => new { ImageData = p.ImageData, ImageUrl = p.ImageUrl, FileName = p.FileName }).ToList()
                    };
                    var requestJson = JsonConvert.SerializeObject(request);
                    var content = new StringContent(requestJson, Encoding.UTF8, "application/json");

                    var updateResponse = await client.PutAsync($"{API_URL}/Ads/{ad.Id}?userId={_user.Id}", content);
                    if (updateResponse.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Объявление успешно обновлено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadMyAds();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось обновить объявление.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void DeleteAdButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Ad ad)
        {
            var result = MessageBox.Show($"Вы уверены, что хотите удалить '{ad.Title}'?", "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using var client = new HttpClient();
                    var response = await client.DeleteAsync($"{API_URL}/Ads/{ad.Id}?userId={_user.Id}");
                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Объявление успешно удалено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadMyAds();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось удалить объявление.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
