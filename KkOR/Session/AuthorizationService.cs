using System;
using KkOR.Model;

namespace KkOR.Session
{
    public class AuthorizationService
    {
        private readonly SessionManager sessionManager;

        public AuthorizationService(SessionManager sessionManager)
        {
            this.sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        }

        public Member RequireMember()
        {
            if (sessionManager.GetCurrentSession() is not MemberSession memberSession)
                throw new UnauthorizedAccessException("A művelethez tag (Member) jogosultság szükséges.");

            return memberSession.Member;
        }

        public ClubLeader RequireLeader()
        {
            if (sessionManager.GetCurrentSession() is not LeaderSession leaderSession)
                throw new UnauthorizedAccessException("A művelethez klubvezető (Leader) jogosultság szükséges.");

            return leaderSession.ClubLeader;
        }

        public void RequireAdmin()
        {
            if (sessionManager.GetCurrentSession() is not AdminSession)
                throw new UnauthorizedAccessException("A művelethez adminisztrátor (Admin) jogosultság szükséges.");
        }

        public void RequireLeaderOfClub(Club club)
        {
            ArgumentNullException.ThrowIfNull(club);

            ClubLeader leader = RequireLeader();
            if (!string.Equals(club.LeaderId, leader.MemberId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException(
                    $"Nincs vezetői jogosultságod a(z) '{club.Name}' ({club.ClubId}) klubhoz.");
            }
        }
    }
}
