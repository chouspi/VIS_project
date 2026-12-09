using ServisniEvidence.Models;

namespace ServisniEvidence.Presentation
{
    public static class RepairRowMapper
    {
        public static RepairRow ToRow(RepairDetails details)
        {
            Repair repair = details.Repair;
            RepairRow row = new RepairRow();
            row.Uuid = repair.Uuid;
            row.WorkOrder = FormatText(repair.WorkOrder);
            row.Device = FormatText(details.DeviceSerialNumber);
            row.Customer = FormatText(details.CustomerName);
            row.Project = FormatText(details.ProjectName);
            row.InDate = repair.InDate;
            row.OutDate = repair.OutDate;
            row.IsClosed = repair.IsClosed;
            return row;
        }

        private static string FormatText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "—";
            }

            return value;
        }
    }
}
