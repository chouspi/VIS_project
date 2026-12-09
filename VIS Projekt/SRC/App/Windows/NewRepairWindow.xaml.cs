using System.Windows;
using System.Windows.Controls;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Presentation;
using ServisniEvidence.Services;

namespace ServisniEvidence.Windows
{
    public partial class NewRepairWindow : Window
    {
        private readonly RepairsService repairsService = new RepairsService(GlobalConnection.Factory);
        private readonly DevicesService devicesService = new DevicesService(GlobalConnection.Factory);

        public Guid CreatedId { get; private set; }
        public string ResultMessage { get; private set; } = "";

        public NewRepairWindow()
        {
            InitializeComponent();
            InDateBox.Text = DateText.Format(DateTime.Today);
            LoadDevices();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            DeviceSelect.Focus();
        }

        private void LoadDevices()
        {
            List<DeviceOverview> devices = devicesService.GetOverview();
            foreach (DeviceOverview device in devices)
            {
                if (device.Project == null || device.Customer == null)
                {
                    continue;
                }

                ComboBoxItem item = new ComboBoxItem();
                item.Content = FormatDeviceLabel(device);
                item.Tag = device;
                DeviceSelect.Items.Add(item);
            }

            if (DeviceSelect.Items.Count == 1)
            {
                DeviceSelect.SelectedIndex = 0;
            }
            else
            {
                DeviceSelect.SelectedIndex = -1;
            }

            SaveButton.IsEnabled = DeviceSelect.Items.Count > 0;
            if (DeviceSelect.Items.Count == 0)
            {
                ShowError("V úložišti není zařízení s přiřazeným projektem a zákazníkem.");
            }
        }

        private static string FormatDeviceLabel(DeviceOverview device)
        {
            if (string.IsNullOrWhiteSpace(device.TypeName))
            {
                return device.Device.SerialNumber;
            }

            return device.Device.SerialNumber + " · " + device.TypeName;
        }

        private DeviceOverview? GetSelectedDevice()
        {
            ComboBoxItem? item = DeviceSelect.SelectedItem as ComboBoxItem;
            if (item == null)
            {
                return null;
            }

            return item.Tag as DeviceOverview;
        }

        private void Device_Changed(object sender, SelectionChangedEventArgs e)
        {
            DeviceOverview? device = GetSelectedDevice();
            if (device == null)
            {
                CustomerText.Text = "—";
                ProjectText.Text = "—";
                return;
            }

            if (device.Customer != null && !string.IsNullOrWhiteSpace(device.Customer.Name))
            {
                CustomerText.Text = device.Customer.Name;
            }
            else
            {
                CustomerText.Text = "—";
            }

            if (device.Project != null && !string.IsNullOrWhiteSpace(device.Project.Name))
            {
                ProjectText.Text = device.Project.Name;
            }
            else
            {
                ProjectText.Text = "—";
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;

            DateTime? inDate = DateText.Parse(InDateBox.Text);
            if (!inDate.HasValue)
            {
                ShowError("Zadejte platné datum příjmu.");
                return;
            }

            DeviceOverview? device = GetSelectedDevice();
            Guid deviceUuid = Guid.Empty;
            if (device != null)
            {
                deviceUuid = device.Device.Uuid;
            }

            try
            {
                Repair repair = new Repair();
                repair.DeviceUuid = deviceUuid;
                repair.WorkOrder = WorkOrderBox.Text;
                repair.Fault = FaultBox.Text;
                repair.InDate = inDate.Value;

                CreatedId = repairsService.ReceiveRepair(repair);
                ResultMessage = "Oprava přijata.";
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
