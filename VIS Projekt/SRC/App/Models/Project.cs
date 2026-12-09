namespace ServisniEvidence.Models
{
    public class Project
    {
        public Guid Uuid { get; set; }
        public Guid CustomerUuid { get; set; }
        public string Name { get; set; } = "";
        public string? Place { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
