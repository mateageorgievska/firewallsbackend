namespace Models
{
    public class RemoveFirewallRuleRequest
    {
        public long firewallId { get; set; } 
        public string publicIp { get; set; }
        public string label { get; set; }
        public string project { get; set; }
    }
}
