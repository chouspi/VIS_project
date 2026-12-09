using System.Windows;
using System.Windows.Controls;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Services;

namespace ServisniEvidence.Windows
{
    public partial class MainWindow : Window
    {
        private bool updatingStorage;

        public MainWindow()
        {
            InitializeComponent();
            SelectCurrentStorage();
            ApplyRole();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadSelectedTab();
        }

        private void SelectCurrentStorage()
        {
            updatingStorage = true;
            if (GlobalConnection.Config.Type == ConnectionType.SQL)
            {
                StorageSelect.SelectedIndex = 0;
            }
            else
            {
                StorageSelect.SelectedIndex = 1;
            }

            updatingStorage = false;
        }

        private static string? GetCurrentUsername()
        {
            User? user = App.CurrentUser;
            if (user == null)
            {
                return null;
            }

            return user.Username;
        }

        private void Storage_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (updatingStorage || !IsLoaded || StorageSelect.SelectedIndex < 0)
            {
                return;
            }

            ConnectionType storage;
            if (StorageSelect.SelectedIndex == 0)
            {
                storage = ConnectionType.SQL;
            }
            else
            {
                storage = ConnectionType.Json;
            }

            if (storage == GlobalConnection.Config.Type)
            {
                return;
            }

            LoginWindow login = new LoginWindow(storage, GetCurrentUsername());
            login.Owner = this;
            bool? result = login.ShowDialog();
            User? user = login.AuthenticatedUser;
            if (result != true || user == null)
            {
                SelectCurrentStorage();
                return;
            }

            App.CurrentUser = user;
            GlobalConnection.Configure(storage);
            ApplyRole();
            LoadSelectedTab();
        }

        private void MainTabs_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && e.Source == MainTabs)
            {
                LoadSelectedTab();
            }
        }

        private void ApplyRole()
        {
            bool canManageCustomers = CustomersService.CanManageCustomers(App.CurrentUser);
            if (!canManageCustomers && CustomersTab.IsSelected)
            {
                MainTabs.SelectedItem = RepairsTab;
            }

            if (canManageCustomers)
            {
                CustomersTab.Visibility = Visibility.Visible;
            }
            else
            {
                CustomersTab.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadSelectedTab()
        {
            if (RepairsTab.IsSelected)
            {
                RepairsPage.LoadRepairs();
            }
            else if (DevicesTab.IsSelected)
            {
                DevicesPage.LoadDevices();
            }
            else if (CustomersTab.IsSelected)
            {
                CustomersPage.LoadCustomers();
            }
        }

        private void DevicesPage_DeviceDeleted(object? sender, EventArgs e)
        {
            RepairsPage.LoadRepairs();
        }

        private void CustomersPage_CustomerSaved(object? sender, EventArgs e)
        {
            RepairsPage.LoadRepairs();
        }
    }
}
