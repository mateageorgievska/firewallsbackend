namespace Models
{
    public class ParticipantDto
    {
        public string Email { get; set; } = default!;
        public string? Name { get; set; }
    }

    public class EmailRequestDto
    {
        public ParticipantDto Sender { get; set; } = default!;
        public List<ParticipantDto> To { get; set; } = default!;
        public string Subject { get; set; } = default!;
        public string? TextContent { get; set; }
        public string? HtmlContent { get; set; }
    }
}
