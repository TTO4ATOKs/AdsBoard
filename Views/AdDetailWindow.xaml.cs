using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Client.Models;
using Newtonsoft.Json;

namespace Client.Views
{
    public partial class AdDetailWindow : Window
    {
        private const string API_URL = "http://localhost:7777/api";
        private readonly Ad _ad;
        private readonly User? _currentUser;
        private readonly Action? _onAdDeleted;

        public AdDetailWindow(Ad ad, User? currentUser = null, Action? onAdDeleted = null)
        {
            InitializeComponent();
            _ad = ad;
            _currentUser = currentUser;
            _onAdDeleted = onAdDeleted;
            
            TitleText.Text = ad.Title;
            CostText.Text = $"{ad.Cost:F2} BYN";
            CategoryText.Text = ad.CategoryName;
            DateText.Text = ad.PublicationDate.ToString("yyyy-MM-dd");
            DescriptionText.Text = ad.Description;
            AuthorNameText.Text = ad.UserName;
            AuthorPhoneText.Text = string.IsNullOrWhiteSpace(ad.UserPhoneNumber) ? "не указан" : ad.UserPhoneNumber;

            // Show delete button only for administrators
            if (_currentUser != null && _currentUser.Role == UserRole.Administrator)
            {
                DeleteButton.Visibility = Visibility.Visible;
            }
            else
            {
                DeleteButton.Visibility = Visibility.Collapsed;
            }

            if (ad.Photos != null && ad.Photos.Any())
            {
                LoadPhotos(ad.Photos);
            }
            else
            {
                var noPhotosText = new TextBlock
                {
                    Text = "Фотографии отсутствуют",
                    FontStyle = System.Windows.FontStyles.Italic,
                    Foreground = System.Windows.Media.Brushes.Gray,
                    Margin = new Thickness(10)
                };
                PhotosPanel.Children.Add(noPhotosText);
            }
        }

        private void LoadPhotos(List<Photo> photos)
        {
            PhotosPanel.Children.Clear();
            
            foreach (var photo in photos)
            {
                try
                {
                    BitmapImage bitmap;
                    
                    // Try URL first, then Base64
                    if (!string.IsNullOrWhiteSpace(photo.ImageUrl))
                    {
                        bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(photo.ImageUrl, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                    }
                    else if (!string.IsNullOrWhiteSpace(photo.ImageData))
                    {
                        var imageBytes = Convert.FromBase64String(photo.ImageData);
                        bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.StreamSource = new MemoryStream(imageBytes);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                    }
                    else
                    {
                        continue;
                    }

                    var image = new System.Windows.Controls.Image
                    {
                        Source = bitmap,
                        Width = 180,
                        Height = 180,
                        Stretch = System.Windows.Media.Stretch.UniformToFill,
                        Margin = new Thickness(5)
                    };

                    var border = new Border
                    {
                        Child = image,
                        BorderBrush = System.Windows.Media.Brushes.LightGray,
                        BorderThickness = new Thickness(1),
                        Margin = new Thickness(5),
                        CornerRadius = new System.Windows.CornerRadius(5)
                    };

                    PhotosPanel.Children.Add(border);
                }
                catch (Exception ex)
                {
                    // Skip invalid images
                    var errorText = new TextBlock
                    {
                        Text = $"Ошибка загрузки изображения: {photo.FileName}",
                        Foreground = System.Windows.Media.Brushes.Red,
                        Margin = new Thickness(5)
                    };
                    PhotosPanel.Children.Add(errorText);
                }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentUser == null || _currentUser.Role != UserRole.Administrator)
            {
                return;
            }

            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить объявление '{_ad.Title}'?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using var client = new HttpClient();
                    var response = await client.DeleteAsync($"{API_URL}/Ads/{_ad.Id}?userId={_currentUser.Id}");
                    var responseText = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Объявление успешно удалено!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        _onAdDeleted?.Invoke();
                        Close();
                    }
                    else
                    {
                        var error = JsonConvert.DeserializeObject<ErrorResponse>(responseText);
                        MessageBox.Show(error?.message ?? error?.Message ?? "Не удалось удалить объявление.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}

