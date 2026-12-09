using System.Windows;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Presentation;
using ServisniEvidence.Services;

namespace ServisniEvidence.Windows
{
    public partial class AddDeviceWindow : Window
    {
        private readonly DevicesService devicesService = new DevicesService(GlobalConnection.Factory);

        public Guid CreatedId { get; private set; }

        public AddDeviceWindow()
        {
            InitializeComponent();
            InstalledAtBox.Text = DateText.Format(DateTime.Today);
            LoadOptions();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            TypeSelect.Focus();
        }

        private void LoadOptions()
        {
            List<DeviceType> types = devicesService.GetActiveDeviceTypes(App.CurrentUser);
            List<Project> projects = devicesService.GetProjects(App.CurrentUser);

            TypeSelect.ItemsSource = types;
            ProjectSelect.ItemsSource = projects;

            if (types.Count == 1)
            {
                TypeSelect.SelectedIndex = 0;
            }
            else
            {
                TypeSelect.SelectedIndex = -1;
            }

            if (projects.Count == 1)
            {
                ProjectSelect.SelectedIndex = 0;
            }
            else
            {
                ProjectSelect.SelectedIndex = -1;
            }

            if (types.Count == 0 || projects.Count == 0)
            {
                SaveButton.IsEnabled = false;
                ShowError("Pro přidání zařízení musí být v úložišti alespoň jeden aktivní typ a projekt.");
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;

            DateTime? installedAt = DateText.Parse(InstalledAtBox.Text);
            if (!installedAt.HasValue)
            {
                ShowError("Zadejte platné datum instalace.");
                return;
            }

            int typeId = 0;
            int? selectedType = TypeSelect.SelectedValue as int?;
            if (selectedType.HasValue)
            {
                typeId = selectedType.Value;
            }

            Guid projectUuid = Guid.Empty;
            Guid? selectedProject = ProjectSelect.SelectedValue as Guid?;
            if (selectedProject.HasValue)
            {
                projectUuid = selectedProject.Value;
            }

            try
            {
                CreatedId = devicesService.AddDevice(SerialBox.Text, typeId, projectUuid, installedAt.Value, App.CurrentUser);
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
