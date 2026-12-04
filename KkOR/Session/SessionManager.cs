using System;
using System.Collections.Generic;
using System.Text;
using KkOR.Data;
using KkOR.Model;

namespace KkOR.Session
{
    public class SessionManager
    {
        private readonly DataStorage _data;
        private Session? _currentSession;

        public SessionManager(DataStorage data)
        {
            _data = data;
        }

        public Session StartSession(UserRole role, string? memberId = null)
        {
            _currentSession = null;

            switch (role)
            {
                case UserRole.Member:
                    {
                        if (string.IsNullOrWhiteSpace(memberId))
                            throw new ArgumentException("Member ID is required!");
                        Member? member = _data.GetMemberById(memberId);

                        if (member == null || member is ClubLeader)
                            throw new InvalidOperationException("Invalid member!");
                        _currentSession = new MemberSession(member);
                        break;
                    }
                case UserRole.Leader:
                    {
                        if (string.IsNullOrWhiteSpace(memberId))
                            throw new ArgumentException("Leader ID is required!");
                        Member? member = _data.GetMemberById(memberId);

                        if (member is not ClubLeader leader)
                            throw new InvalidOperationException("Invalid club leader!");

                        _currentSession = new LeaderSession(leader);
                        break;
                    }
                case UserRole.Admin:
                    _currentSession = new AdminSession();
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(role));
            }
            return _currentSession;
        }

        public void EndSession()
        {
            _currentSession = null;
        }

        public Session? GetCurrentSession()
        {
            return _currentSession;
        }
    }
}
