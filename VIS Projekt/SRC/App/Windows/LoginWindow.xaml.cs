using System.Windows;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Services;

namespace ServisniEvidence.Windows
{
    public partial class LoginWindow : Window
    {
        private readonly AuthenticationService authenticationService = new AuthenticationService(GlobalConnection.Factory);
        private readonly ConnectionType storage;

        public User? AuthenticatedUser { get; private set; }

        public LoginWindow(ConnectionType storage, string? username = null)
        {
            InitializeComponent();
            this.storage = storage;

            if (storage == ConnectionType.SQL)
            {
                Title = "Přihlášení k SQL Serveru";
            }
            else
            {
                Title = "Přihlášení k JSON";
            }

            if (username != null)
            {
                UsernameBox.Text = username;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (UsernameBox.Text.Length > 0)
            {
                PasswordBox.Focus();
            }
            else
            {
                UsernameBox.Focus();
            }
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            try
            {
                AuthenticatedUser = authenticationService.Authenticate(storage, UsernameBox.Text, PasswordBox.Password);
                if (AuthenticatedUser != null)
                {
                    PasswordBox.Clear();
                    DialogResult = true;
                    return;
                }

                ShowError("Nesprávné uživatelské jméno nebo heslo.");
            }
            catch (Exception exception)
            {
                ShowError("Přihlášení se nepodařilo. " + exception.Message);
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
            PasswordBox.Clear();
            PasswordBox.Focus();
        }
    }
}
