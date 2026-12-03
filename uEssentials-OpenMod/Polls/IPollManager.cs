#nullable enable
using System.Collections.Generic;
using OpenMod.API.Ioc;

namespace UEssentialsOpenMod.Polls
{
    [Service]
    public interface IPollManager
    {
        bool StartPoll(string name, string description, ulong creatorId, int duration);
        bool StopPoll(string name);
        Poll? GetPoll(string name);
        bool TryVote(string pollName, ulong voterId, bool isYesVote);
        IEnumerable<Poll> GetActivePolls();
    }
}
