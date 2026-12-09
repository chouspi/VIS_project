using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Presentation;
using ServisniEvidence.Services;
using ServisniEvidence.Windows;

namespace ServisniEvidence.Views
{
    public partial class RepairsView : UserControl
    {
        private static readonly CompareInfo SearchComparer = CultureInfo.GetCultureInfo("cs-CZ").CompareInfo;
        private readonly RepairsService repairsService = new RepairsService(GlobalConnection.Factory);
        private List<RepairRow> rows = new List<RepairRow>();
        private ListCollectionView? view;
        private bool loadFailed;

        public RepairsView()
        {
            InitializeComponent();
        }

        public void LoadRepairs()
        {
            LoadRepairs(null, null);
        }

        private void LoadRepairs(Guid? selectedId, string? message)
        {
            SetFeedback("");
            loadFailed = false;

            try
            {
                rows = new List<RepairRow>();
                foreach (RepairDetails details in repairsService.GetOverview())
                {
                    rows.Add(RepairRowMapper.ToRow(details));
                }

                rows.Sort(CompareRows);
            }
            catch (Exception exception)
            {
                rows = new List<RepairRow>();
                loadFailed = true;
                SetFeedback((message + " " + exception.Message).Trim());
            }

            view = new ListCollectionView(rows);
            view.Filter = MatchesFilter;
            RepairsGrid.ItemsSource = view;
            AddButton.IsEnabled = !loadFailed;
            UpdateEmptyState();

            if (!loadFailed)
            {
                SetFeedback(message);
            }

            if (selectedId.HasValue)
            {
                SelectRow(selectedId.Value);
            }
        }

        private static int CompareRows(RepairRow a, RepairRow b)
        {
            int byDate = b.InDate.CompareTo(a.InDate);
            if (byDate != 0)
            {
                return byDate;
            }

            return string.Compare(a.WorkOrder, b.WorkOrder, StringComparison.CurrentCultureIgnoreCase);
        }

        private bool MatchesFilter(object item)
        {
            RepairRow? row = item as RepairRow;
            if (row == null)
            {
                return false;
            }

            if (StatusFilter.SelectedIndex == 1 && row.IsClosed)
            {
                return false;
            }

            if (StatusFilter.SelectedIndex == 2 && !row.IsClosed)
            {
                return false;
            }

            string query = SearchBox.Text.Trim();
            if (query.Length == 0)
            {
                return true;
            }

            if (ContainsQuery(row.WorkOrder, query) ||
                ContainsQuery(row.Device, query) ||
                ContainsQuery(row.Customer, query) ||
                ContainsQuery(row.Project, query))
            {
                return true;
            }

            return false;
        }

        private static bool ContainsQuery(string value, string query)
        {
            return SearchComparer.IndexOf(value, query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (view == null)
            {
                return;
            }

            view.Refresh();
            UpdateEmptyState();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadRepairs(GetSelectedRepairId(), "Přehled obnoven.");
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                NewRepairWindow dialog = new NewRepairWindow();
                dialog.Owner = Window.GetWindow(this);
                if (dialog.ShowDialog() == true)
                {
                    SearchBox.Clear();
                    StatusFilter.SelectedIndex = 0;
                    LoadRepairs(dialog.CreatedId, dialog.ResultMessage);
                }
            }
            catch (Exception exception)
            {
                ShowError("Nová oprava", exception.Message);
            }
        }

        private void RepairsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            DataGridRow? clickedRow = sender as DataGridRow;
            RepairRow? row = null;
            if (clickedRow != null)
            {
                row = clickedRow.Item as RepairRow;
            }

            if (e.ChangedButton == MouseButton.Left && row != null)
            {
                e.Handled = true;
                OpenDetail(row);
            }
        }

        private void OpenDetail(RepairRow row)
        {
            try
            {
                RepairDetails? details = repairsService.GetDetailById(row.Uuid);
                if (details == null)
                {
                    LoadRepairs(null, "Oprava už v přehledu není.");
                    return;
                }

                RepairDetailWindow dialog = new RepairDetailWindow(details);
                dialog.Owner = Window.GetWindow(this);
                if (dialog.ShowDialog() == true)
                {
                    LoadRepairs(row.Uuid, dialog.ResultMessage);
                }
            }
            catch (Exception exception)
            {
                ShowError("Detail opravy", exception.Message);
            }
        }

        private Guid? GetSelectedRepairId()
        {
            RepairRow? selected = RepairsGrid.SelectedItem as RepairRow;
            if (selected == null)
            {
                return null;
            }

            return selected.Uuid;
        }

        private void SelectRow(Guid repairUuid)
        {
            RepairRow? selected = null;
            foreach (RepairRow row in rows)
            {
                if (row.Uuid == repairUuid)
                {
                    selected = row;
                    break;
                }
            }

            if (selected != null && view != null && view.Contains(selected))
            {
                RepairsGrid.SelectedItem = selected;
                RepairsGrid.ScrollIntoView(selected);
            }
        }

        private void UpdateEmptyState()
        {
            if (view != null && !view.IsEmpty)
            {
                EmptyState.Visibility = Visibility.Collapsed;
            }
            else
            {
                EmptyState.Visibility = Visibility.Visible;
            }

            if (loadFailed)
            {
                EmptyHeading.Text = "Přehled se nepodařilo načíst";
                EmptyDescription.Text = "Zkuste obnovit přehled nebo přepnout úložiště.";
            }
            else if (rows.Count == 0)
            {
                EmptyHeading.Text = "Zatím tu nejsou žádné opravy";
                EmptyDescription.Text = "První opravu založíte tlačítkem Nová oprava.";
            }
            else
            {
                EmptyHeading.Text = "Žádná oprava neodpovídá hledání";
                EmptyDescription.Text = "Upravte hledaný text nebo filtr stavu.";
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

        private void ShowError(string caption, string message)
        {
            MessageBox.Show(Window.GetWindow(this), message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
