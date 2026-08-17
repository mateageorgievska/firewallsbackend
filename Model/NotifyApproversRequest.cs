namespace Models
{
    public class NotifyApproversRequest
    {
        public string RequestId { get; set; } = default!;
        public string Project { get; set; } = default!;
        public string PublicIp { get; set; } = default!;
        public string Port { get; set; } = default!;
        public string RequestedBy { get; set; } = default!;
    }
}
