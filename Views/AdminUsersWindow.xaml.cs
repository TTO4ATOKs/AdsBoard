using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Client.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Client.Views;

public partial class AdminUsersWindow : Window
{
    private const string API_URL = "http://localhost:7777/api";
    private readonly User _currentUser;
    private readonly ObservableCollection<User> _users = new();

    public AdminUsersWindow(User currentUser)
    {
        InitializeComponent();
        _currentUser = currentUser;
        UsersDataGrid.ItemsSource = _users;
        LoadUsers();
    }

    private async void LoadUsers()
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"{API_URL}/Users?adminId={_currentUser.Id}");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new CamelCasePropertyNamesContractResolver()
                };
                var users = JsonConvert.DeserializeObject<List<User>>(json, settings) ?? new();
                _users.Clear();
                foreach (var user in users)
                {
                    _users.Add(user);
                }
            }
            else
            {
                var errorText = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Ошибка загрузки пользователей: {errorText}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AddUserButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new UserEditDialog();
        if (dialog.ShowDialog() == true)
        {
            CreateUser(dialog.Login, dialog.Password, dialog.Name, dialog.PhoneNumber, dialog.Role);
        }
    }

    private async void CreateUser(string login, string password, string name, string phoneNumber, UserRole role)
    {
        try
        {
            using var client = new HttpClient();
            var request = new
            {
                Login = login,
                Password = password,
                Name = name,
                PhoneNumber = phoneNumber ?? "",
                Role = role
            };
            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{API_URL}/Users?adminId={_currentUser.Id}", content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Пользователь успешно создан!", "Успех", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                LoadUsers();
            }
            else
            {
                var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
                MessageBox.Show(error?.message ?? error?.Message ?? "Не удалось создать пользователя.", 
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void EditUserButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is User user)
        {
            // Load full user data with password from server
            try
            {
                using var client = new HttpClient();
                var response = await client.GetAsync($"{API_URL}/Users/{user.Id}?adminId={_currentUser.Id}");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var settings = new JsonSerializerSettings
                    {
                        ContractResolver = new CamelCasePropertyNamesContractResolver()
                    };
                    var fullUser = JsonConvert.DeserializeObject<User>(json, settings);
                    if (fullUser != null)
                    {
                        var dialog = new UserEditDialog(fullUser);
                        if (dialog.ShowDialog() == true)
                        {
                            UpdateUser(user.Id, dialog.Login, dialog.Password, dialog.Name, dialog.PhoneNumber, dialog.Role);
                        }
                    }
                }
                else
                {
                    MessageBox.Show("Не удалось загрузить данные пользователя", "Ошибка", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void UpdateUser(int id, string login, string password, string name, string phoneNumber, UserRole role)
    {
        try
        {
            using var client = new HttpClient();
            // Always include password when admin is editing
            var request = new
            {
                Login = login,
                Password = password,
                Name = name,
                PhoneNumber = phoneNumber ?? "",
                Role = role
            };
            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PutAsync($"{API_URL}/Users/{id}?userId={_currentUser.Id}", content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Пользователь успешно обновлен!", "Успех", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                LoadUsers();
            }
            else
            {
                var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
                MessageBox.Show(error?.message ?? error?.Message ?? "Не удалось обновить пользователя.", 
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void DeleteUserButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is User user)
        {
            // Check how many ads the user has
            int adCount = 0;
            try
            {
                using var client = new HttpClient();
                var response = await client.GetAsync($"{API_URL}/Ads/user/{user.Id}");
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

            string message = $"Вы уверены, что хотите удалить пользователя '{user.Login}'?";
            if (adCount > 0)
            {
                message += $"\n\nВНИМАНИЕ: Будет удалено {adCount} объявлений этого пользователя вместе с пользователем!";
            }

            var result = MessageBox.Show(
                message, 
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                DeleteUser(user.Id);
            }
        }
    }

    private async void DeleteUser(int id)
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.DeleteAsync($"{API_URL}/Users/{id}?adminId={_currentUser.Id}");
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Пользователь успешно удален!", "Успех", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                LoadUsers();
            }
            else
            {
                var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
                MessageBox.Show(error?.message ?? error?.Message ?? "Не удалось удалить пользователя.", 
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UsersDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Selection changed handler if needed
    }
}

