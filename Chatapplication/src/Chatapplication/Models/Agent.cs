using Chatapplication.AppConst;

namespace Chatapplication.Models
{
    public class Agent
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public AgentSeniority Seniority { get; set; }
        public string TeamId { get; set; }
        public ShiftType Shift { get; set; }
        public bool IsOnShift { get; set; }
        public bool IsAvailable => IsOnShift && CurrentChats < MaxConcurrency;
        public int CurrentChats { get; set; } = 0;
        public int MaxConcurrency => (int)(10 * GetEfficiency());

        public double GetEfficiency()
        {
            return Seniority switch
            {
                AgentSeniority.Junior => 0.4,
                AgentSeniority.MidLevel => 0.6,
                AgentSeniority.Senior => 0.8,
                AgentSeniority.TeamLead => 0.5,
                _ => 0.4
            };
        }
    }
}
