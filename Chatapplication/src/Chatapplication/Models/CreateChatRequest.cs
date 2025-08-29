namespace Chatapplication.Models
{
    public class CreateChatRequest
    {
        public string UserId { get; set; } = string.Empty;
    }
    public class CreateChatResponse
    {
        public string ChatId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
