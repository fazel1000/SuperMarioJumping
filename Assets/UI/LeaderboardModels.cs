// Assets/Scripts/LeaderboardModels.cs
using System;

namespace Game.Leaderboard
{
    [Serializable]
    public class LeaderboardEntryData
    {
        public string playerName;
        public string playerCountry;
        public float time;
    }

    [Serializable]
    public class LeaderboardResponse
    {
        public bool ok;
        public LeaderboardEntryData[] entries;
        public string id;
        public string error;
    }
}
