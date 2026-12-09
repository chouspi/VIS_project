using System.Windows;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Services;

namespace ServisniEvidence.Windows
{
    public partial class CustomerEditorWindow : Window
    {
        private readonly CustomersService customersService = new CustomersService(GlobalConnection.Factory);
        private readonly Customer? original;

        public Guid SavedId { get; private set; }

        public CustomerEditorWindow(Customer? customer)
        {
            InitializeComponent();
            original = customer;

            if (customer == null)
            {
                Title = "Přidat zákazníka";
                HeadingText.Text = "Přidat zákazníka";
            }
            else
            {
                Title = "Upravit zákazníka";
                HeadingText.Text = "Upravit zákazníka";
                NameBox.Text = DisplayText(customer.Name);
                EmailBox.Text = DisplayText(customer.Email);
                PhoneBox.Text = DisplayText(customer.Phone);
                StreetBox.Text = DisplayText(customer.Street);
                TownBox.Text = DisplayText(customer.Town);
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            NameBox.Focus();
        }

        private static string DisplayText(string? value)
        {
            if (value == null)
            {
                return "";
            }

            return value;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;

            try
            {
                Customer customer = new Customer();
                if (original != null)
                {
                    // Preda se puvodni Uuid a UpdatedAt kvuli optimistickemu zamykani ve sluzbe.
                    customer.Uuid = original.Uuid;
                    customer.UpdatedAt = original.UpdatedAt;
                }

                customer.Name = NameBox.Text;
                customer.Email = EmailBox.Text;
                customer.Phone = PhoneBox.Text;
                customer.Street = StreetBox.Text;
                customer.Town = TownBox.Text;

                SavedId = customersService.Save(customer, App.CurrentUser);
                DialogResult = true;
            }
            catch (Exception exception)
            {
                ShowError(exception.Message);
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
