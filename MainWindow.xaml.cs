using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Windows;
using Client.Models;
using Client.Views;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Client;

public partial class MainWindow : Window
{
    private const string API_URL = "http://localhost:7777/api";

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        var login = LoginTextBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            ShowError("Пожалуйста, введите логин и пароль");
            return;
        }

        LoginButton.IsEnabled = false;

        try
        {
            using var client = new HttpClient();
            var request = new { Login = login, Password = password };
            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{API_URL}/Auth/login", content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
                };
                var user = JsonConvert.DeserializeObject<User>(responseText, settings);
                if (user != null)
                {
                    var adsWindow = new AdsWindow(user);
                    adsWindow.Show();
                    this.Close();
                    return;
                }
            }

            var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
            ShowError(error?.message ?? error?.Message ?? "Ошибка входа");
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка: {ex.Message}");
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }

    private void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new RegisterDialog();
        if (dialog.ShowDialog() == true)
        {
            RegisterAndLogin(dialog.Login, dialog.Password, dialog.UserName, dialog.PhoneNumber);
        }
    }

    private async void RegisterAndLogin(string login, string password, string name, string phoneNumber)
    {
        RegisterButton.IsEnabled = false;

        try
        {
            using var client = new HttpClient();
            var request = new { Login = login, Password = password, Name = name, PhoneNumber = phoneNumber ?? "" };
            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{API_URL}/Auth/register", content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new CamelCasePropertyNamesContractResolver()
                };
                var user = JsonConvert.DeserializeObject<User>(responseText, settings);
                if (user != null)
                {
                    var adsWindow = new AdsWindow(user);
                    adsWindow.Show();
                    this.Close();
                    return;
                }
            }

            var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
            ShowError(error?.message ?? error?.Message ?? "Ошибка регистрации");
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка: {ex.Message}");
        }
        finally
        {
            RegisterButton.IsEnabled = true;
        }
    }

    private void GuestButton_Click(object sender, RoutedEventArgs e)
    {
        var guestUser = new User { Id = 0, Login = "Гость", Name = "Гость", Role = UserRole.Guest };
        var adsWindow = new AdsWindow(guestUser);
        adsWindow.Show();
        this.Close();
    }

    private void ShowError(string message)
    {
        if (ErrorMessage != null)
        {
            ErrorMessage.Text = message;
            ErrorMessage.Visibility = Visibility.Visible;
        }
        else
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
