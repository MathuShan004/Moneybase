using Chatapplication.Models;

namespace Chatapplication.Services
{
    public interface IChatService
    {
        Task<CreateChatResponse> CreateChatSession(CreateChatRequest request);
        Task<string> PollChatSession(string chatId);
        Task ProcessQueue();
        Task MonitorSessions();
        List<ChatSession> GetQueueStatus();
        List<Agent> GetAgentStatus();
    }
}
