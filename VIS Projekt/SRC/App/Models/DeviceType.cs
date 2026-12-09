namespace ServisniEvidence.Models
{
    public class DeviceType
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Manufacturer { get; set; } = "";
        public string? Model { get; set; }
        public int WarrantyMonths { get; set; } = 24;
        public bool IsActive { get; set; } = true;
    }
}
