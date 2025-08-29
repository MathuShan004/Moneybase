using Chatapplication.AppConst;

namespace Chatapplication.Models
{
    public class ChatSession
    {
        public string Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastPollAt { get; set; }
        public ChatStatus Status { get; set; }
        public string? AssignedAgentId { get; set; }
        public string? TeamId { get; set; }
        public int PollCount { get; set; } = 0;
    }
}
