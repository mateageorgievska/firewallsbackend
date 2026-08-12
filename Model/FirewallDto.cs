namespace Models
{
    public class FirewallDto
    {
        public int? id { get; set; }
        public string? name { get; set; }
        public Dictionary<string, string>? labels { get; set; }
        public DateTime? created { get; set; }
        public List<HetznerRule> rules { get; set; }
        public List<AppliedToField> applied_to { get; set; }
    }
}
