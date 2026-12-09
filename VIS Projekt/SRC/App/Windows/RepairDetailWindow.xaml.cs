using System.Windows;
using System.Windows.Controls;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Presentation;
using ServisniEvidence.Services;

namespace ServisniEvidence.Windows
{
    public partial class RepairDetailWindow : Window
    {
        private readonly RepairDetails details;
        private readonly RepairsService repairsService = new RepairsService(GlobalConnection.Factory);

        public string ResultMessage { get; private set; } = "";

        public RepairDetailWindow(RepairDetails details)
        {
            InitializeComponent();
            this.details = details;
            FillDetails();
            ConfigureState();
            LoadWorks();
        }

        private void FillDetails()
        {
            string workOrder = FormatText(details.Repair.WorkOrder);
            Title = "Detail opravy " + workOrder;
            HeadingText.Text = "Detail opravy " + workOrder;

            DeviceText.Text = FormatDevice(details.DeviceSerialNumber, details.DeviceTypeName);
            CustomerText.Text = FormatText(details.CustomerName);
            ProjectText.Text = FormatText(details.ProjectName);
            FaultText.Text = FormatText(details.Repair.Fault);
            InDateText.Text = DateText.Format(details.Repair.InDate);

            if (details.Repair.IsClosed)
            {
                OutDateInfoRow.Visibility = Visibility.Visible;
                OutDateText.Text = DateText.Format(details.Repair.OutDate);
                StatusText.Text = "Uzavřená";
            }
            else
            {
                OutDateInfoRow.Visibility = Visibility.Collapsed;
                StatusText.Text = "Otevřená";
            }
        }

        private void ConfigureState()
        {
            if (details.Repair.IsClosed)
            {
                AddWorkButton.Visibility = Visibility.Collapsed;
                OutDateInputPanel.Visibility = Visibility.Collapsed;
                StatusButton.Content = "Znovu otevřít";

                bool canUnlock = RepairsService.CanUnlock(App.CurrentUser);
                StatusButton.IsEnabled = canUnlock;
                if (!canUnlock)
                {
                    StatusButton.ToolTip = "Uzavřenou opravu může odemknout pouze administrátor.";
                    ToolTipService.SetShowOnDisabled(StatusButton, true);
                }
            }
            else
            {
                AddWorkButton.Visibility = Visibility.Visible;
                OutDateInputPanel.Visibility = Visibility.Visible;
                StatusButton.Content = "Uzavřít opravu";
                StatusButton.IsEnabled = true;

                DateTime defaultOutDate = DateTime.Today;
                if (details.Repair.InDate.Date > defaultOutDate)
                {
                    defaultOutDate = details.Repair.InDate.Date;
                }

                OutDateBox.Text = DateText.Format(defaultOutDate);
            }
        }

        private void LoadWorks()
        {
            try
            {
                List<RepairWork> works = repairsService.GetWorks(details.Repair.Uuid);
                WorksGrid.ItemsSource = works;
                if (works.Count == 0)
                {
                    EmptyWorksText.Visibility = Visibility.Visible;
                }
                else
                {
                    EmptyWorksText.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception exception)
            {
                ShowError(exception.Message);
            }
        }

        private void AddWork_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            AddWorkWindow dialog = new AddWorkWindow(details.Repair.Uuid);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                LoadWorks();
            }
        }

        private void ChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            bool close = !details.Repair.IsClosed;

            if (!close)
            {
                if (!RepairsService.CanUnlock(App.CurrentUser))
                {
                    return;
                }

                MessageBoxResult answer = MessageBox.Show(
                    this,
                    "Oprava se znovu otevře a datum výdeje se smaže. Pokračovat?",
                    "Znovu otevřít opravu",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question,
                    MessageBoxResult.No);

                if (answer != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            try
            {
                DateTime? outDate = null;
                if (close)
                {
                    outDate = DateText.Parse(OutDateBox.Text);
                }

                repairsService.ChangeStatus(details.Repair.Uuid, details.Repair.IsClosed, close, outDate, App.CurrentUser);
                if (close)
                {
                    ResultMessage = "Oprava uzavřena.";
                }
                else
                {
                    ResultMessage = "Oprava znovu otevřena.";
                }

                DialogResult = true;
            }
            catch (Exception exception)
            {
                ShowError(exception.Message);
            }
        }

        private static string FormatDevice(string serialNumber, string? typeName)
        {
            string serial = FormatText(serialNumber);
            if (string.IsNullOrWhiteSpace(typeName))
            {
                return serial;
            }

            return serial + " · " + typeName;
        }

        private static string FormatText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "-";
            }

            return value;
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
