namespace Models
{
    public class AppliedToField
    {
        public string type { get; set; }
        public LabelSelectorDto label_selector { get; set; }
        public List<AppliedToResourceDto> applied_to_resources { get; set; } = new();
    }
    public class LabelSelectorDto
    {
        public string selector { get; set; } // DEV, PRD, UAT
    }

    public class AppliedToResourceDto
    {
        public string type { get; set; } // e.g. "server"
        public ServerDto server { get; set; }
    }

    public class ServerDto
    {
        public int id { get; set; }
    }
}
