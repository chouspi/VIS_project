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

        public void LoadDevices(string message = "", Guid? selectedId = null)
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

                SetFeedback(message);
            }
            catch (Exception exception)
            {
                DevicesGrid.ItemsSource = null;
                EmptyText.Text = "Zařízení se nepodařilo načíst.";
                EmptyText.Visibility = Visibility.Visible;
                SetFeedback((message + " " + exception.Message).Trim());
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
                    LoadDevices("Zařízení přidáno.", dialog.CreatedId);
                }
            }
            catch (Exception exception)
            {
                SetFeedback(exception.Message);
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
                LoadDevices("Zařízení " + device.Device.SerialNumber + " bylo odstraněno.");

                EventHandler? handler = DeviceDeleted;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            }
            catch (Exception exception)
            {
                SetFeedback(exception.Message);
            }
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
