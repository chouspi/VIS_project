using System.Globalization;
using System.Windows;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Presentation;
using ServisniEvidence.Services;

namespace ServisniEvidence.Windows
{
    public partial class AddWorkWindow : Window
    {
        private readonly Guid repairUuid;
        private readonly RepairsService repairsService = new RepairsService(GlobalConnection.Factory);

        public AddWorkWindow(Guid repairUuid)
        {
            InitializeComponent();
            this.repairUuid = repairUuid;
            DoneAtBox.Text = DateText.Format(DateTime.Today);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            DescriptionBox.Focus();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;

            decimal hours;
            if (!TryParseDecimal(HoursBox.Text, out hours))
            {
                ShowError("Zadejte platný počet hodin.");
                return;
            }

            decimal price;
            if (!TryParseDecimal(PriceBox.Text, out price))
            {
                ShowError("Zadejte platnou cenu.");
                return;
            }

            DateTime? doneAt = DateText.Parse(DoneAtBox.Text);
            if (!doneAt.HasValue)
            {
                ShowError("Zadejte platné datum práce.");
                return;
            }

            try
            {
                RepairWork work = new RepairWork();
                work.Description = DescriptionBox.Text;
                work.Hours = hours;
                work.Price = price;
                work.DoneAt = doneAt.Value;

                repairsService.AddWork(repairUuid, work);
                DialogResult = true;
            }
            catch (Exception exception)
            {
                ShowError(exception.Message);
            }
        }

        private static bool TryParseDecimal(string text, out decimal value)
        {
            string normalized = text.Trim().Replace(',', '.');
            return decimal.TryParse(
                normalized,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out value);
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
