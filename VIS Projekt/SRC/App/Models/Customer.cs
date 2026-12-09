namespace ServisniEvidence.Models
{
    public class Customer
    {
        public Guid Uuid { get; set; }
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Street { get; set; }
        public string? Town { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
