using System.Windows;
using System.Windows.Controls;
using Client.Models;

namespace Client.Views;

public partial class UserEditDialog : Window
{
    public string Login { get; private set; } = string.Empty;
    public string Password { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public UserRole Role { get; private set; } = UserRole.User;

    public UserEditDialog(User? user = null)
    {
        InitializeComponent();
        
        if (user != null)
        {
            LoginTextBox.Text = user.Login;
            LoginTextBox.IsReadOnly = true; // Don't allow changing login when editing
            // Show password for admin editing (password is loaded from server)
            PasswordTextBox.Text = user.Password ?? "";
            NameTextBox.Text = user.Name;
            PhoneNumberTextBox.Text = user.PhoneNumber;
            
            // Set role in combo box
            foreach (ComboBoxItem item in RoleComboBox.Items)
            {
                if (item.Tag != null && int.TryParse(item.Tag.ToString(), out int roleValue) && (UserRole)roleValue == user.Role)
                {
                    RoleComboBox.SelectedItem = item;
                    break;
                }
            }
        }
        else
        {
            // New user - select User role by default
            foreach (ComboBoxItem item in RoleComboBox.Items)
            {
                if (item.Tag?.ToString() == "1")
                {
                    RoleComboBox.SelectedItem = item;
                    break;
                }
            }
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var login = LoginTextBox.Text.Trim();
        var password = PasswordTextBox.Text;
        var name = NameTextBox.Text.Trim();
        var phoneNumber = PhoneNumberTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(login))
        {
            MessageBox.Show("Логин не может быть пустым", "Ошибка валидации", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Имя не может быть пустым", "Ошибка валидации", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Password validation
        bool isEditing = LoginTextBox.IsReadOnly;
        if (!isEditing && (string.IsNullOrWhiteSpace(password) || password.Length < 3))
        {
            MessageBox.Show("Пароль должен содержать минимум 3 символа", "Ошибка валидации", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        
        // For editing, password is always sent (admin can see and change it)
        if (isEditing && string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Пароль не может быть пустым", "Ошибка валидации", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Login = login;
        Password = password;
        Name = name;
        PhoneNumber = phoneNumber;
        
        // Get role from selected ComboBoxItem
        if (RoleComboBox.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag != null)
        {
            if (int.TryParse(selectedItem.Tag.ToString(), out int roleValue))
            {
                Role = (UserRole)roleValue;
            }
        }
        else
        {
            Role = UserRole.User;
        }

        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}

