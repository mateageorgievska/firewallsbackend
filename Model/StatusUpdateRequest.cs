using Newtonsoft.Json;

namespace Models
{
    public class StatusUpdateRequest
    {
        [JsonProperty("requestId")]
        public string RequestId { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }
    }

}
