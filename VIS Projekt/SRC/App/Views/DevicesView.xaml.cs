using System.Windows;
using System.Windows.Controls;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Services;
using ServisniEvidence.Windows;

namespace ServisniEvidence.Views
{
    public partial class DevicesView : UserControl
    {
        private readonly DevicesService devicesService = new DevicesService(GlobalConnection.Factory);

        public event EventHandler? DeviceDeleted;

        public DevicesView()
        {
            InitializeComponent();
        }

        public void LoadDevices(Guid? selectedId = null)
        {
            AddButton.IsEnabled = DevicesService.CanAddDevice(App.CurrentUser);

            try
            {
                List<DeviceOverview> devices = devicesService.GetOverview();
                DevicesGrid.ItemsSource = devices;
                DevicesGrid.SelectedItem = null;

                if (selectedId.HasValue)
                {
                    foreach (DeviceOverview device in devices)
                    {
                        if (device.Device.Uuid == selectedId.Value)
                        {
                            DevicesGrid.SelectedItem = device;
                            DevicesGrid.ScrollIntoView(device);
                            break;
                        }
                    }
                }

                EmptyText.Text = "V úložišti nejsou žádná zařízení.";
                if (devices.Count == 0)
                {
                    EmptyText.Visibility = Visibility.Visible;
                }
                else
                {
                    EmptyText.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception exception)
            {
                DevicesGrid.ItemsSource = null;
                EmptyText.Text = "Zařízení se nepodařilo načíst.";
                EmptyText.Visibility = Visibility.Visible;
                ShowError("Zařízení", exception.Message);
            }

            UpdateDeleteButton();
        }

        private void DevicesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateDeleteButton();
        }

        private void UpdateDeleteButton()
        {
            bool canDelete = DevicesService.CanDeleteDevice(App.CurrentUser);
            DeviceOverview? selected = DevicesGrid.SelectedItem as DeviceOverview;
            DeleteButton.IsEnabled = canDelete && selected != null;

            if (canDelete)
            {
                DeleteButton.ToolTip = null;
            }
            else
            {
                DeleteButton.ToolTip = "Zařízení může odstranit pouze administrátor.";
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!DevicesService.CanAddDevice(App.CurrentUser))
            {
                return;
            }

            try
            {
                AddDeviceWindow dialog = new AddDeviceWindow();
                dialog.Owner = Window.GetWindow(this);
                if (dialog.ShowDialog() == true)
                {
                    LoadDevices(dialog.CreatedId);
                }
            }
            catch (Exception exception)
            {
                ShowError("Přidat zařízení", exception.Message);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            User? user = App.CurrentUser;
            DeviceOverview? device = DevicesGrid.SelectedItem as DeviceOverview;
            if (!DevicesService.CanDeleteDevice(user) || device == null)
            {
                return;
            }

            string prompt = "Zařízení " + device.Device.SerialNumber +
                            " bude trvale odstraněno včetně všech jeho oprav. Počet oprav: " +
                            device.RepairCount + ".";

            MessageBoxResult answer = MessageBox.Show(Window.GetWindow(this), prompt, "Odstranit zařízení", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                devicesService.DeleteDeviceWithRepairs(device.Device.Uuid, user);
                LoadDevices();

                EventHandler? handler = DeviceDeleted;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
            catch (Exception exception)
            {
                ShowError("Odstranit zařízení", exception.Message);
            }
        }

        private void ShowError(string caption, string message)
        {
            MessageBox.Show(Window.GetWindow(this), message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
