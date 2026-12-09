namespace ServisniEvidence.Models
{
    public class DeviceOverview
    {
        public Device Device { get; set; } = new Device();
        public string? TypeName { get; set; }
        public Project? Project { get; set; }
        public Customer? Customer { get; set; }
        public int RepairCount { get; set; }
    }
}
