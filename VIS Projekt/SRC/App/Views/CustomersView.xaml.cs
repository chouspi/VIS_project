using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Services;
using ServisniEvidence.Windows;

namespace ServisniEvidence.Views
{
    public partial class CustomersView : UserControl
    {
        private readonly CustomersService customersService = new CustomersService(GlobalConnection.Factory);

        public event EventHandler? CustomerSaved;

        public CustomersView()
        {
            InitializeComponent();
        }

        public void LoadCustomers(Guid? selectedId = null, string message = "")
        {
            bool allowed = CustomersService.CanManageCustomers(App.CurrentUser);
            AddButton.IsEnabled = allowed;
            RefreshButton.IsEnabled = allowed;

            try
            {
                List<Customer> customers;
                if (allowed)
                {
                    customers = customersService.GetCustomers(App.CurrentUser);
                }
                else
                {
                    customers = new List<Customer>();
                }

                CustomersGrid.ItemsSource = customers;
                CustomersGrid.SelectedItem = null;

                if (selectedId.HasValue)
                {
                    foreach (Customer customer in customers)
                    {
                        if (customer.Uuid == selectedId.Value)
                        {
                            CustomersGrid.SelectedItem = customer;
                            CustomersGrid.ScrollIntoView(customer);
                            break;
                        }
                    }
                }

                EmptyText.Text = "V úložišti zatím nejsou žádní zákazníci.";
                if (customers.Count == 0 && allowed)
                {
                    EmptyText.Visibility = Visibility.Visible;
                }
                else
                {
                    EmptyText.Visibility = Visibility.Collapsed;
                }

                SetFeedback(message);
            }
            catch (Exception exception)
            {
                CustomersGrid.ItemsSource = null;
                EmptyText.Text = "Zákazníky se nepodařilo načíst.";
                EmptyText.Visibility = Visibility.Visible;
                SetFeedback((message + " " + exception.Message).Trim());
            }

            UpdateEditButton();
        }

        private void CustomersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateEditButton();
        }

        private void UpdateEditButton()
        {
            Customer? selected = CustomersGrid.SelectedItem as Customer;
            EditButton.IsEnabled = CustomersService.CanManageCustomers(App.CurrentUser) && selected != null;
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor(null);
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            Customer? customer = CustomersGrid.SelectedItem as Customer;
            if (customer != null)
            {
                OpenEditor(customer);
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (!CustomersService.CanManageCustomers(App.CurrentUser))
            {
                return;
            }

            LoadCustomers(GetSelectedCustomerId(), "Seznam obnoven.");
        }

        private void CustomersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            DataGridRow? clickedRow = sender as DataGridRow;
            Customer? customer = null;
            if (clickedRow != null)
            {
                customer = clickedRow.Item as Customer;
            }

            if (e.ChangedButton == MouseButton.Left && customer != null)
            {
                e.Handled = true;
                OpenEditor(customer);
            }
        }

        private void OpenEditor(Customer? customer)
        {
            if (!CustomersService.CanManageCustomers(App.CurrentUser))
            {
                return;
            }

            try
            {
                CustomerEditorWindow dialog = new CustomerEditorWindow(customer);
                dialog.Owner = Window.GetWindow(this);
                if (dialog.ShowDialog() == true)
                {
                    string message = "Zákazník přidán.";
                    if (customer != null)
                    {
                        message = "Zákazník upraven.";
                    }

                    LoadCustomers(dialog.SavedId, message);

                    EventHandler? handler = CustomerSaved;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                }
            }
            catch (Exception exception)
            {
                SetFeedback(exception.Message);
            }
        }

        private Guid? GetSelectedCustomerId()
        {
            Customer? selected = CustomersGrid.SelectedItem as Customer;
            if (selected == null)
            {
                return null;
            }

            return selected.Uuid;
        }

        private void SetFeedback(string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                Feedback.Text = "";
                Feedback.Visibility = Visibility.Collapsed;
            }
            else
            {
                Feedback.Text = message;
                Feedback.Visibility = Visibility.Visible;
            }
        }
    }
}
