using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Client.Models;

namespace Client.Views
{
    public partial class CreateAdDialog : Window
    {
        private readonly List<Photo> _photos = new();
        private readonly Ad? _existingAd;

        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public decimal Cost { get; private set; }
        public int CategoryId { get; set; }
        public List<Photo>? Photos => _photos.Any() ? _photos : null;

        public CreateAdDialog(List<Category> categories, Ad? existingAd = null)
        {
            InitializeComponent();
            _existingAd = existingAd;
            
            foreach (var category in categories)
            {
                CategoryComboBox.Items.Add(new ComboBoxItem
                {
                    Content = category.Name,
                    Tag = category.Id
                });
            }
            
            if (existingAd != null)
            {
                Title = existingAd.Title;
                Description = existingAd.Description;
                Cost = existingAd.Cost;
                CategoryId = categories.FirstOrDefault(c => c.Name == existingAd.CategoryName)?.Id ?? 0;
                
                TitleTextBox.Text = Title;
                DescriptionTextBox.Text = Description;
                CostTextBox.Text = Cost.ToString();
                
                if (CategoryComboBox.Items.Count > 0)
                {
                    foreach (ComboBoxItem item in CategoryComboBox.Items)
                    {
                        if (item.Tag is int id && id == CategoryId)
                        {
                            CategoryComboBox.SelectedItem = item;
                            break;
                        }
                    }
                }

                if (existingAd.Photos != null)
                {
                    _photos.AddRange(existingAd.Photos);
                    UpdatePhotosDisplay();
                }

                CreateButton.Content = "Обновить";
                this.Title = "Редактировать объявление";
            }
            else
            {
                if (CategoryComboBox.Items.Count > 0)
                    CategoryComboBox.SelectedIndex = 0;
            }
        }

        private void AddPhotosButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|All files (*.*)|*.*",
                Multiselect = true
            };

            if (openFileDialog.ShowDialog() == true)
            {
                foreach (var fileName in openFileDialog.FileNames)
                {
                    try
                    {
                        var imageBytes = File.ReadAllBytes(fileName);
                        var base64String = Convert.ToBase64String(imageBytes);
                        
                        _photos.Add(new Photo
                        {
                            ImageData = base64String,
                            FileName = Path.GetFileName(fileName)
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка загрузки изображения {fileName}: {ex.Message}", 
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                UpdatePhotosDisplay();
            }
        }

        private void UpdatePhotosDisplay()
        {
            PhotosPanel.Children.Clear();
            
            foreach (var photo in _photos)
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
                        Width = 120,
                        Height = 120,
                        Stretch = System.Windows.Media.Stretch.UniformToFill,
                        Margin = new Thickness(5)
                    };

                    var stackPanel = new StackPanel
                    {
                        Orientation = Orientation.Vertical,
                        Margin = new Thickness(5)
                    };

                    stackPanel.Children.Add(image);
                    
                    var removeButton = new Button
                    {
                        Content = "Удалить",
                        Padding = new Thickness(5),
                        Margin = new Thickness(2),
                        Tag = photo
                    };
                    removeButton.Click += (s, e) =>
                    {
                        if (s is Button btn && btn.Tag is Photo p)
                        {
                            _photos.Remove(p);
                            UpdatePhotosDisplay();
                        }
                    };
                    stackPanel.Children.Add(removeButton);

                    PhotosPanel.Children.Add(stackPanel);
                }
                catch
                {
                    // Skip invalid images
                }
            }
        }
        
        private void AddPhotoByUrlButton_Click(object sender, RoutedEventArgs e)
        {
            if (PhotoUrlTextBox.Visibility == Visibility.Collapsed)
            {
                PhotoUrlTextBox.Visibility = Visibility.Visible;
                PhotoUrlTextBox.Focus();
                return;
            }
            
            var url = PhotoUrlTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(url))
            {
                MessageBox.Show("Пожалуйста, введите URL изображения", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || 
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                MessageBox.Show("Пожалуйста, введите корректный URL (начинающийся с http:// или https://)", 
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            try
            {
                _photos.Add(new Photo
                {
                    ImageUrl = url,
                    FileName = Path.GetFileName(uri.AbsolutePath) ?? "image.jpg"
                });
                PhotoUrlTextBox.Text = "";
                PhotoUrlTextBox.Visibility = Visibility.Collapsed;
                UpdatePhotosDisplay();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления изображения: {ex.Message}", 
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateButton_Click(object sender, RoutedEventArgs e)
        {
            Title = TitleTextBox.Text.Trim();
            Description = DescriptionTextBox.Text.Trim();

            if (string.IsNullOrEmpty(Title))
            {
                MessageBox.Show("Пожалуйста, введите название", "Ошибка валидации", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(Description))
            {
                MessageBox.Show("Пожалуйста, введите описание", "Ошибка валидации", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(CostTextBox.Text.Trim(), out var cost) || cost < 0)
            {
                MessageBox.Show("Пожалуйста, введите корректную цену", "Ошибка валидации", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (CategoryComboBox.SelectedItem is ComboBoxItem selectedItem && 
                selectedItem.Tag is int categoryId)
            {
                CategoryId = categoryId;
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите категорию", "Ошибка валидации", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Cost = cost;
            DialogResult = true;
            Close();
        }

        private void PhotoUrlTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddPhotoByUrlButton_Click(sender, e);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
