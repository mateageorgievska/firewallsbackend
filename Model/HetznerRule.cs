namespace Models
{
    public class HetznerRule
    {
        public string direction { get; set; }
        public string protocol { get; set; }
        public string port { get; set; }
        public string description { get; set; }
        public List<string> source_ips { get; set; }
    }
}
