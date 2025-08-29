using Chatapplication.Models;
using Chatapplication.Services;
using Microsoft.AspNetCore.Mvc;

namespace Chatapplication.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly ILogger<ChatController> _logger;
        public ChatController(IChatService chatService, ILogger<ChatController> logger)
        {
            _chatService = chatService;
            _logger = logger;
        }
        [HttpPost("create")]
        public async Task<IActionResult> CreateChat([FromBody] CreateChatRequest request)
        {
            var response = await _chatService.CreateChatSession(request);
            return Ok(response);
        }
        [HttpGet("poll/{chatId}")]
        public async Task<IActionResult> PollChat(string chatId)
        {
            var status = await _chatService.PollChatSession(chatId);
            return Ok(new { chatId, status });
        }
        [HttpGet("queue/status")]
        public IActionResult GetQueueStatus()
        {
            var queueStatus = _chatService.GetQueueStatus();
            return Ok(queueStatus);
        }
        [HttpGet("agents/status")]
        public IActionResult GetAgentStatus()
        {
            var agentStatus = _chatService.GetAgentStatus();
            return Ok(agentStatus);
        }
    }
}
