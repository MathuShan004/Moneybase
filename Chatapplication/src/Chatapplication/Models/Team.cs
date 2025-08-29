using Chatapplication.AppConst;

namespace Chatapplication.Models
{
    public class Team
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<Agent> Agents { get; set; } = new();
        public ShiftType? Shift { get; set; } // null for overflow team

        public int GetCapacity()
        {
            return (int)Agents.Where(a => a.IsOnShift).Sum(a => a.MaxConcurrency);
        }

        public int GetMaxQueueSize()
        {
            return (int)(GetCapacity() * 1.5);
        }
    }
}
