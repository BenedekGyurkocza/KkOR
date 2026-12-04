using System;
using System.Collections.Generic;
using System.Text;
using KkOR.Model;

namespace KkOR.Session
{
    public class LeaderSession : Session
    {
        public ClubLeader ClubLeader { get; }

        public LeaderSession(ClubLeader clubLeader)
        {
            ClubLeader = clubLeader;
        }
    }
}
