namespace Models
{
    public class CompleteApprovalRequest
    {
        public string RequestId { get; set; } = default!;
        public bool Approved { get; set; }
    }
}
