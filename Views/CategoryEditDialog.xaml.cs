using System.Windows;
using Client.Models;

namespace Client.Views;

public partial class CategoryEditDialog : Window
{
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    public CategoryEditDialog(Category? category = null)
    {
        InitializeComponent();
        
        if (category != null)
        {
            NameTextBox.Text = category.Name;
            DescriptionTextBox.Text = category.Description;
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NameTextBox.Text.Trim();
        var description = DescriptionTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Название категории не может быть пустым", "Ошибка валидации", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Name = name;
        Description = description;

        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}

