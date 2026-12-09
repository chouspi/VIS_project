namespace ServisniEvidence.Models
{
    public class Device
    {
        public Guid Uuid { get; set; }
        public int DeviceTypeId { get; set; }
        public Guid ProjectUuid { get; set; }
        public string SerialNumber { get; set; } = "";
        public DateTime InstalledAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
