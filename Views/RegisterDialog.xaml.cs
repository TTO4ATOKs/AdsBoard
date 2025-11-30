using System.Windows;

namespace Client.Views
{
    public partial class RegisterDialog : Window
    {
        public string Login { get; private set; } = string.Empty;
        public string Password { get; private set; } = string.Empty;
        public string UserName { get; private set; } = string.Empty;
        public string PhoneNumber { get; private set; } = string.Empty;

        public RegisterDialog()
        {
            InitializeComponent();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            Login = LoginTextBox.Text.Trim();
            Password = PasswordBox.Password;
            UserName = NameTextBox.Text.Trim();
            PhoneNumber = PhoneTextBox.Text.Trim();

            ErrorMessage.Visibility = Visibility.Collapsed;

            if (string.IsNullOrWhiteSpace(Login))
            {
                ShowError("Пожалуйста, введите логин");
                LoginTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                ShowError("Пожалуйста, введите пароль");
                PasswordBox.Focus();
                return;
            }

            if (Password.Length < 3)
            {
                ShowError("Пароль должен содержать не менее 3 символов");
                PasswordBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(UserName))
            {
                ShowError("Пожалуйста, введите ваше имя");
                NameTextBox.Focus();
                return;
            }

            if (UserName.Length < 2)
            {
                ShowError("Имя должно содержать не менее 2 символов");
                NameTextBox.Focus();
                return;
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void ShowError(string message)
        {
            ErrorMessage.Text = message;
            ErrorMessage.Visibility = Visibility.Visible;
        }
    }
}
