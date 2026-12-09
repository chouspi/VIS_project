namespace ServisniEvidence.Dao.Models
{
    public class RepairData
    {
        public Guid Uuid { get; set; }
        public Guid DeviceUuid { get; set; }
        public string WorkOrder { get; set; } = "";
        public string? Fault { get; set; }
        public DateTime InDate { get; set; }
        public DateTime? OutDate { get; set; }
        public bool IsClosed { get; set; }
    }
}
