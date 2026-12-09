namespace ServisniEvidence.Models
{
    public class RepairWork
    {
        public Guid Uuid { get; set; }
        public Guid RepairUuid { get; set; }
        public string Description { get; set; } = "";
        public decimal Hours { get; set; }
        public decimal Price { get; set; }
        public DateTime DoneAt { get; set; }
    }
}
