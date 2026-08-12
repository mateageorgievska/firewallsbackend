namespace Models
{
    public class FirewallRuleRequest
    {
        public long firewallId { get; set; }
        public string publicIp { get; set; }
        public string duration { get; set; }
        public string port { get; set; }
        public string project { get; set; }
        public string user { get; set; }
        public string labelSelector { get; set; }
    }
}
