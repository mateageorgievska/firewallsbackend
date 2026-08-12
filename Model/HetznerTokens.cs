namespace Models
{
    public class HetznerTokens
    {
        // "{PROJECT}_{ENV}", e.g. "AFRICAP_TST", "AFRICAP_PRD"
        public Dictionary<string, string> Tokens { get; set; } = new();
    }
}
