using Chatapplication.AppConst;
using Chatapplication.CustomExceptions;
using Chatapplication.Models;
using System.Collections.Concurrent;

namespace Chatapplication.Services
{
    public class ChatService : IChatService
    {
        private readonly ConcurrentQueue<ChatSession> _mainQueue = new();
        private readonly ConcurrentQueue<ChatSession> _overflowQueue = new();
        private readonly ConcurrentDictionary<string, ChatSession> _activeSessions = new();
        private readonly List<Team> _teams;
        private readonly Team _overflowTeam;
        private readonly ILogger<ChatService> _logger;
        private readonly Timer _monitorTimer;
        private readonly Timer _queueProcessorTimer;
        public ChatService(ILogger<ChatService> logger)
        {
            _logger = logger;
            _teams = InitializeTeams();
            _overflowTeam = InitializeOverflowTeam();

            _monitorTimer = new Timer(async _ => await MonitorSessions(), null, TimeSpan.Zero, TimeSpan.FromSeconds(3));
            _queueProcessorTimer = new Timer(async _ => await ProcessQueue(), null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
        }

        private Team? InitializeOverflowTeam()
        {
            var agents = new List<Agent>();
            for (int i = 1; i <= 6; i++)
            {
                agents.Add(new Agent
                {
                    Id = $"OF{i}",
                    Name = $"Overflow Agent {i}",
                    Seniority = AgentSeniority.Junior,
                    TeamId = "Overflow",
                    Shift = ShiftType.Morning,
                    IsOnShift = false
                });
            }

            return new Team
            {
                Id = "Overflow",
                Name = "Overflow Team",
                Shift = null,
                Agents = agents
            };
        }

        private List<Team>? InitializeTeams()
        {
            return new List<Team>
        {
            new Team
            {
                Id = "A",
                Name = "Team A",
                Shift = ShiftType.Morning,
                Agents = new List<Agent>
                {
                    new Agent { Id = "A1", Name = "Team Lead A", Seniority = AgentSeniority.TeamLead, TeamId = "A", Shift = ShiftType.Morning, IsOnShift = true },
                    new Agent { Id = "A2", Name = "Mid Level A1", Seniority = AgentSeniority.MidLevel, TeamId = "A", Shift = ShiftType.Morning, IsOnShift = true },
                    new Agent { Id = "A3", Name = "Mid Level A2", Seniority = AgentSeniority.MidLevel, TeamId = "A", Shift = ShiftType.Morning, IsOnShift = true },
                    new Agent { Id = "A4", Name = "Junior A", Seniority = AgentSeniority.Junior, TeamId = "A", Shift = ShiftType.Morning, IsOnShift = true }
                }
            },
            new Team
            {
                Id = "B",
                Name = "Team B",
                Shift = ShiftType.Afternoon,
                Agents = new List<Agent>
                {
                    new Agent { Id = "B1", Name = "Senior B", Seniority = AgentSeniority.Senior, TeamId = "B", Shift = ShiftType.Afternoon, IsOnShift = false },
                    new Agent { Id = "B2", Name = "Mid Level B", Seniority = AgentSeniority.MidLevel, TeamId = "B", Shift = ShiftType.Afternoon, IsOnShift = false },
                    new Agent { Id = "B3", Name = "Junior B1", Seniority = AgentSeniority.Junior, TeamId = "B", Shift = ShiftType.Afternoon, IsOnShift = false },
                    new Agent { Id = "B4", Name = "Junior B2", Seniority = AgentSeniority.Junior, TeamId = "B", Shift = ShiftType.Afternoon, IsOnShift = false }
                }
            },
            new Team
            {
                Id = "C",
                Name = "Team C",
                Shift = ShiftType.Night,
                Agents = new List<Agent>
                {
                    new Agent { Id = "C1", Name = "Mid Level C1", Seniority = AgentSeniority.MidLevel, TeamId = "C", Shift = ShiftType.Night, IsOnShift = false },
                    new Agent { Id = "C2", Name = "Mid Level C2", Seniority = AgentSeniority.MidLevel, TeamId = "C", Shift = ShiftType.Night, IsOnShift = false }
                }
            }
        };
        }

        public async Task<CreateChatResponse> CreateChatSession(CreateChatRequest request)
        {
            if (request == null)
                throw new InvalidChatRequestException("Request cannot be null");

            if (string.IsNullOrWhiteSpace(request.UserId))
                throw new InvalidChatRequestException("UserId is required");
            try 
            {
                var chatSession = new ChatSession
                {
                    Id = Guid.NewGuid().ToString(),
                    CreatedAt = DateTime.UtcNow,
                    LastPollAt = DateTime.UtcNow,
                    Status = ChatStatus.Queued
                };

                var activeTeams = _teams.Where(t => t.Agents.Any(a => a.IsOnShift)).ToList();

                if (!activeTeams.Any())
                    throw new AgentUnavailableException();

                var totalCapacity = activeTeams.Sum(t => t.GetCapacity());
                var maxQueueSize = (int)(totalCapacity * 1.5);

                // Check if main queue is full
                if (_mainQueue.Count >= maxQueueSize)
                {
                    // Check if it's office hours and overflow is available
                    if (IsOfficeHours() && !_overflowTeam.Agents.Any(a => a.IsOnShift))
                    {
                        // Activate overflow team
                        foreach (var agent in _overflowTeam.Agents)
                        {
                            agent.IsOnShift = true;
                        }
                        _logger.LogInformation("Overflow team activated due to queue capacity");
                    }

                    // Check overflow queue capacity
                    var overflowCapacity = _overflowTeam.GetCapacity();
                    var overflowMaxQueue = (int)(overflowCapacity * 1.5);

                    if (_overflowQueue.Count >= overflowMaxQueue)
                    {
                        throw new QueueFullException();
                    }

                    _overflowQueue.Enqueue(chatSession);
                }
                else
                {
                    _mainQueue.Enqueue(chatSession);
                }

                if (!_activeSessions.TryAdd(chatSession.Id, chatSession))
                {
                    _logger.LogWarning($"Failed to add chat session {chatSession.Id} to active sessions");
                    throw new ChatServiceException("Failed to create chat session", 500);
                }

                _logger.LogInformation($"Chat session {chatSession.Id} created and queued for user {request.UserId}");

                return new CreateChatResponse
                {
                    ChatId = chatSession.Id,
                    Status = "OK",
                    Message = "Chat session created and queued"
                };

            }
            catch (ChatServiceException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error creating chat session for user {UserId}", request.UserId);
                throw new ChatServiceException("An unexpected error occurred while creating the chat session", ex);
            }
        }

        public List<Agent> GetAgentStatus()
        {
            try
            {
                return GetAllAgents();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting agent status");
                throw new ChatServiceException("Failed to retrieve agent status", ex);
            }
        }

        public  List<ChatSession> GetQueueStatus()
        {
            try
            {
                var queuedSessions = new List<ChatSession>();

                // Add sessions from main queue
                var mainQueueArray = _mainQueue.ToArray();
                queuedSessions.AddRange(mainQueueArray);

                // Add sessions from overflow queue
                var overflowQueueArray = _overflowQueue.ToArray();
                queuedSessions.AddRange(overflowQueueArray);

                // Add active sessions
                queuedSessions.AddRange(_activeSessions.Values.Where(s => s.Status == ChatStatus.Active));

                return queuedSessions.OrderBy(s => s.CreatedAt).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting queue status");
                throw new ChatServiceException("Failed to retrieve queue status", ex);
            }

        }

        public async Task MonitorSessions()
        {
            try
            {
                var cutoffTime = DateTime.UtcNow.AddSeconds(-3); // 3 seconds without poll = inactive
                var sessionsToDeactivate = _activeSessions.Values
                    .Where(s => s.Status == ChatStatus.Active && s.LastPollAt < cutoffTime)
                    .ToList();

                foreach (var session in sessionsToDeactivate)
                {
                    session.Status = ChatStatus.Inactive;

                    // Free up the agent
                    if (!string.IsNullOrEmpty(session.AssignedAgentId))
                    {
                        var agent = GetAllAgents().FirstOrDefault(a => a.Id == session.AssignedAgentId);
                        if (agent != null)
                        {
                            agent.CurrentChats = Math.Max(0, agent.CurrentChats - 1);
                            _logger.LogInformation($"Agent {agent.Id} freed from inactive chat {session.Id}");
                        }
                    }

                    _logger.LogInformation($"Chat session {session.Id} marked as inactive due to lack of polling");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error monitoring sessions");
                // Don't rethrow here as this is a background process
            }
        }

        public async Task<string> PollChatSession(string chatId)
        {
            if (string.IsNullOrWhiteSpace(chatId))
                throw new ArgumentException("ChatId cannot be null or empty", nameof(chatId));

            try
            {
                if (!_activeSessions.TryGetValue(chatId, out var session))
                    throw new ChatNotFoundException(chatId);

                session.LastPollAt = DateTime.UtcNow;
                session.PollCount++;

                _logger.LogDebug($"Poll request for chat {chatId}, count: {session.PollCount}, status: {session.Status}");

                return session.Status switch
                {
                    ChatStatus.Queued => "QUEUED",
                    ChatStatus.Active => "ACTIVE",
                    ChatStatus.Inactive => "INACTIVE",
                    ChatStatus.Completed => "COMPLETED",
                    ChatStatus.Refused => "REFUSED",
                    _ => throw new ChatServiceException($"Unknown chat status: {session.Status}")
                };
            }
            catch (ChatServiceException)
            {
                throw; // Re-throw custom exceptions as-is
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error polling chat session {ChatId}", chatId);
                throw new ChatServiceException("An unexpected error occurred while polling the chat session", ex);
            }
        }

        public async Task ProcessQueue()
        {
            try
            {
                await ProcessQueueInternal(_mainQueue, _teams.Where(t => t.Agents.Any(a => a.IsOnShift)).ToList());

                if (_overflowTeam.Agents.Any(a => a.IsOnShift))
                {
                    await ProcessQueueInternal(_overflowQueue, new List<Team> { _overflowTeam });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing queue");
                // Don't rethrow here as this is a background process
            }
        }

        private async Task ProcessQueueInternal(ConcurrentQueue<ChatSession> queue, List<Team> availableTeams)
        {
            if (queue.IsEmpty || !availableTeams.Any())
                return;

            try
            {
                // Get all available agents sorted by seniority (junior first for round-robin)
                var availableAgents = availableTeams
                    .SelectMany(t => t.Agents)
                    .Where(a => a.IsAvailable)
                    .OrderBy(a => (int)a.Seniority)
                    .ThenBy(a => a.CurrentChats)
                    .ToList();

                if (!availableAgents.Any())
                    return;

                while (queue.TryDequeue(out var chatSession) && availableAgents.Any(a => a.IsAvailable))
                {
                    // Find the next available agent using round-robin with junior preference
                    var agent = availableAgents.FirstOrDefault(a => a.IsAvailable);
                    if (agent != null)
                    {
                        // Assign chat to agent
                        chatSession.AssignedAgentId = agent.Id;
                        chatSession.TeamId = agent.TeamId;
                        chatSession.Status = ChatStatus.Active;
                        agent.CurrentChats++;

                        _logger.LogInformation($"Chat {chatSession.Id} assigned to agent {agent.Id} ({agent.Name})");

                        // Update available agents list
                        availableAgents = availableAgents.Where(a => a.IsAvailable).ToList();
                    }
                    else
                    {
                        // No available agents, put back in queue
                        queue.Enqueue(chatSession);
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessQueueInternal");
                throw;
            }
        }
        private bool IsOfficeHours()
        {
            var now = DateTime.Now;
            return now.Hour >= 8 && now.Hour < 18 && now.DayOfWeek != DayOfWeek.Saturday && now.DayOfWeek != DayOfWeek.Sunday;
        }
        private List<Agent> GetAllAgents()
        {
            var allAgents = new List<Agent>();
            allAgents.AddRange(_teams.SelectMany(t => t.Agents));
            allAgents.AddRange(_overflowTeam.Agents);
            return allAgents;
        }
        public void Dispose()
        {
            _monitorTimer?.Dispose();
            _queueProcessorTimer?.Dispose();
        }

    }
}
