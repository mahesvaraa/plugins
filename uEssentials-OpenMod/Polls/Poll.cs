using System;
using System.Collections.Generic;
using OpenMod.API.Users;

namespace UEssentialsOpenMod.Polls
{
    public class Poll
    {
        public string Name { get; }
        public string Description { get; }
        public ulong CreatorId { get; }
        public int Duration { get; } // in seconds
        public int YesVotes { get; private set; }
        public int NoVotes { get; private set; }
        public HashSet<ulong> Voters { get; }

        public Poll(string name, string description, ulong creatorId, int duration)
        {
            Name = name;
            Description = description;
            CreatorId = creatorId;
            Duration = duration;
            YesVotes = 0;
            NoVotes = 0;
            Voters = new HashSet<ulong>();
        }

        public bool TryVote(ulong voterId, bool isYesVote)
        {
            if (Voters.Contains(voterId))
            {
                return false; // Already voted
            }

            Voters.Add(voterId);
            if (isYesVote)
            {
                YesVotes++;
            }
            else
            {
                NoVotes++;
            }
            return true;
        }
    }
}