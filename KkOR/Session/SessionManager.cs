using System;
using System.Linq;
using KkOR.Data;
using KkOR.Model;

namespace KkOR.Session
{
    public class SessionManager
    {
        private readonly DataStorage _data;
        private Session? currentSession;

        public SessionManager(DataStorage data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }

        public Member[] GetSelectableUsers(UserRole role)
        {
            // kikeressük az adott szerepkörhöz tartozó felhasználókat (a többi szerepkört kiszűrjük)
            return role switch
            {
                UserRole.Member => _data.Members.Values
                    .Where(m => m is not ClubLeader)
                    .OrderBy(m => m.MemberId, StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
                UserRole.Leader => _data.Members.Values
                    .OfType<ClubLeader>()
                    .OrderBy(m => m.MemberId, StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
                UserRole.Admin => Array.Empty<Member>(),
                _ => throw new ArgumentOutOfRangeException(nameof(role))
            };
        }

        public Session StartSession(UserRole role, string? memberId = null)
        {
            // hibás próbálkozás esetén se maradjon bent a korábbi munkamenet
            currentSession = null;

            switch (role)
            {
                case UserRole.Member:
                    {
                        if (string.IsNullOrWhiteSpace(memberId))
                            throw new ArgumentException("Member ID is required!");
                        Member? member = _data.GetMemberById(memberId);

                        if (member == null || member is ClubLeader)
                            throw new InvalidOperationException("Invalid member!");
                        currentSession = new MemberSession(member);
                        break;
                    }
                case UserRole.Leader:
                    {
                        if (string.IsNullOrWhiteSpace(memberId))
                            throw new ArgumentException("Leader ID is required!");
                        Member? member = _data.GetMemberById(memberId);

                        if (member is not ClubLeader leader)
                            throw new InvalidOperationException("Invalid club leader!");

                        currentSession = new LeaderSession(leader);
                        break;
                    }
                case UserRole.Admin:
                    currentSession = new AdminSession();
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(role));
            }
            return currentSession;
        }

        public void EndSession()
        {
            // lezárjuk az aktuális munkamenetet
            currentSession = null;
        }

        public Session? GetCurrentSession()
        {
            return currentSession;
        }

        public UserRole? GetCurrentRole()
        {
            return currentSession switch
            {
                MemberSession => UserRole.Member,
                LeaderSession => UserRole.Leader,
                AdminSession => UserRole.Admin,
                _ => null
            };
        }
    }
}
