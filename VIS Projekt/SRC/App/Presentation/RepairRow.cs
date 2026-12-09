namespace ServisniEvidence.Presentation
{
    public class RepairRow
    {
        public Guid Uuid { get; set; }
        public string WorkOrder { get; set; } = "";
        public string Device { get; set; } = "";
        public string Customer { get; set; } = "";
        public string Project { get; set; } = "";
        public DateTime InDate { get; set; }
        public DateTime? OutDate { get; set; }
        public bool IsClosed { get; set; }

        public string InDateText
        {
            get
            {
                return DateText.Format(InDate);
            }
        }

        public string OutDateText
        {
            get
            {
                return DateText.Format(OutDate);
            }
        }

        public string StatusText
        {
            get
            {
                if (IsClosed)
                {
                    return "Uzavřená";
                }

                return "Otevřená";
            }
        }
    }
}
