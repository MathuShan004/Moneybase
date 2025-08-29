namespace Chatapplication.Models
{
    public class ErrorResponse
    {
        public string Message { get; set; } = string.Empty;
        public string? Details { get; set; }
        public int StatusCode { get; set; }
        public string Timestamp { get; set; } = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
        public string? TraceId { get; set; }
    }
    public class ValidationErrorResponse : ErrorResponse
    {
        public Dictionary<string, string[]> ValidationErrors { get; set; } = new();
    }
}
