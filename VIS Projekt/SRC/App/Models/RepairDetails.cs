namespace ServisniEvidence.Models
{
    public class RepairDetails
    {
        public Repair Repair { get; set; } = new Repair();
        public string DeviceSerialNumber { get; set; } = "";
        public string? DeviceTypeName { get; set; }
        public DateTime? DeviceInstalledAt { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerTown { get; set; }
        public string? ProjectName { get; set; }
    }
}
