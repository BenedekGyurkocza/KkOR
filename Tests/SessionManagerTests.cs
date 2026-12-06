using System;
using KkOR.Data;
using KkOR.Model;
using KkOR.Service;
using KkOR.Session;
using Xunit;

namespace Tests
{
    public class SessionManagerTests
    {
        private readonly DataStorage _data;
        private readonly SessionManager _sessionManager;

        public SessionManagerTests()
        {
            _data = new DataStorage();

            var leader = new ClubLeader
            {
                MemberId = "M001",
                Name = "Teszt Vezető",
                Email = "leader@test.hu",
                Role = "club_leader"
            };

            var member = new Member
            {
                MemberId = "M002",
                Name = "Teszt Tag",
                Email = "member@test.hu",
                Role = "member"
            };

            _data.Members["M001"] = leader;
            _data.Members["M002"] = member;

            _sessionManager = new SessionManager(_data);
        }

        [Fact]
        public void StartSession_ValidMember_ReturnsMemberSession()
        {
            var result = _sessionManager.StartSession(UserRole.Member, "M002");

            Assert.IsType<MemberSession>(result);
        }

        [Fact]
        public void StartSession_ValidLeader_ReturnsLeaderSession()
        {
            var result = _sessionManager.StartSession(UserRole.Leader, "M001");

            Assert.IsType<LeaderSession>(result);
        }

        [Fact]
        public void StartSession_Admin_ReturnsAdminSession()
        {
            var result = _sessionManager.StartSession(UserRole.Admin);

            Assert.IsType<AdminSession>(result);
        }

        [Fact]
        public void StartSession_Admin_DoesNotRequireMemberId()
        {
            var result = _sessionManager.StartSession(UserRole.Admin, null);

            Assert.IsType<AdminSession>(result);
        }

        [Fact]
        public void StartSession_InvalidMemberId_ThrowsException()
        {
            Assert.Throws<InvalidOperationException>(
                () => _sessionManager.StartSession(UserRole.Member, "INVALID"));
        }

        [Fact]
        public void StartSession_MemberWithLeaderId_ThrowsException()
        {
            Assert.Throws<InvalidOperationException>(
                () => _sessionManager.StartSession(UserRole.Member, "M001"));
        }

        [Fact]
        public void StartSession_LeaderWithMemberId_ThrowsException()
        {
            Assert.Throws<InvalidOperationException>(
                () => _sessionManager.StartSession(UserRole.Leader, "M002"));
        }

        [Fact]
        public void StartSession_MemberWithoutId_ThrowsException()
        {
            Assert.Throws<ArgumentException>(
                () => _sessionManager.StartSession(UserRole.Member));
        }

        [Fact]
        public void StartSession_LeaderWithoutId_ThrowsException()
        {
            Assert.Throws<ArgumentException>(
                () => _sessionManager.StartSession(UserRole.Leader));
        }

        [Fact]
        public void StartSession_MemberWithWhitespaceId_ThrowsException()
        {
            Assert.Throws<ArgumentException>(
                () => _sessionManager.StartSession(UserRole.Member, "   "));
        }

        [Fact]
        public void StartSession_LeaderWithWhitespaceId_ThrowsException()
        {
            Assert.Throws<ArgumentException>(
                () => _sessionManager.StartSession(UserRole.Leader, "   "));
        }

        [Fact]
        public void StartSession_InvalidRole_ThrowsException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _sessionManager.StartSession((UserRole)999));
        }

        [Fact]
        public void GetCurrentSession_AfterStart_ReturnsStartedSession()
        {
            var result = _sessionManager.StartSession(UserRole.Member, "M002");

            Assert.Same(result, _sessionManager.GetCurrentSession());
        }

        [Fact]
        public void EndSession_ClearsCurrentSession()
        {
            _sessionManager.StartSession(UserRole.Member, "M002");

            _sessionManager.EndSession();

            Assert.Null(_sessionManager.GetCurrentSession());
        }

        [Fact]
        public void StartSession_InvalidLogin_ClearsPreviousSession()
        {
            _sessionManager.StartSession(UserRole.Member, "M002");

            Assert.Throws<InvalidOperationException>(
                () => _sessionManager.StartSession(UserRole.Member, "INVALID"));

            Assert.Null(_sessionManager.GetCurrentSession());
        }

        [Fact]
        public void AuthorizationService_EnforcesRolesAndClubLeadership()
        {
            var auth = new AuthorizationService(_sessionManager);

            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireMember());
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireLeader());
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireAdmin());

            _sessionManager.StartSession(UserRole.Member, "M002");
            Assert.Equal("M002", auth.RequireMember().MemberId);
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireLeader());
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireAdmin());

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Assert.Equal("M001", auth.RequireLeader().MemberId);
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireMember());
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireAdmin());

            var ownClub = new Club { ClubId = "C1", Name = "Saját", LeaderId = "M001", Active = true };
            var otherClub = new Club { ClubId = "C2", Name = "Másik", LeaderId = "M999", Active = true };
            auth.RequireLeaderOfClub(ownClub);
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireLeaderOfClub(otherClub));

            _sessionManager.StartSession(UserRole.Admin);
            auth.RequireAdmin();
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireMember());
            Assert.Throws<UnauthorizedAccessException>(() => auth.RequireLeader());
        }

        [Fact]
        public void SessionManager_GetSelectableUsersAndCurrentRole_ReturnsExpectedValues()
        {
            Assert.Null(_sessionManager.GetCurrentRole());

            var members = _sessionManager.GetSelectableUsers(UserRole.Member);
            var leaders = _sessionManager.GetSelectableUsers(UserRole.Leader);
            var admins = _sessionManager.GetSelectableUsers(UserRole.Admin);

            Assert.Single(members);
            Assert.Equal("M002", members[0].MemberId);
            Assert.Single(leaders);
            Assert.Equal("M001", leaders[0].MemberId);
            Assert.Empty(admins);

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Assert.Equal(UserRole.Leader, _sessionManager.GetCurrentRole());
        }

        [Fact]
        public void SessionClasses_DelegateFilteringAndActionsCorrectly()
        {
            var cat = new Category { CategoryId = "CAT01", Name = "Sci-Fi", Active = true };
            _data.Categories["CAT01"] = cat;
            _data.Books["B1"] = new Book { BookId = "B1", Title = "Dűne", Author = "Herbert", Isbn = "1", PublishedYear = 1965, CategoryId = "CAT01", Active = true };
            _data.Books["B2"] = new Book { BookId = "B2", Title = "Régi", Author = "Valaki", Isbn = "2", PublishedYear = 1950, CategoryId = "CAT01", Active = false };

            var auth = new AuthorizationService(_sessionManager);
            var services = new ServiceRegistry(_data, auth);

            var leaderSession = (LeaderSession)_sessionManager.StartSession(UserRole.Leader, "M001");
            Club createdClub = leaderSession.CreateClub(services, _data, "Klub 1", "Leírás", "CAT01");
            Assert.Single(leaderSession.GetOwnActiveClubs(services));
            Assert.Single(leaderSession.GetActiveBooks(services));
            Event createdEvent = leaderSession.CreateEvent(services, createdClub.ClubId, "B1", "Dűne Est", DateTime.Now.AddDays(5), "Online", 5, DateTime.Now.AddDays(2));
            Assert.Single(leaderSession.GetOwnClubEvents(services, activeOnly: true));

            var memberSession = (MemberSession)_sessionManager.StartSession(UserRole.Member, "M002");
            memberSession.JoinClub(services, createdClub.ClubId);
            Assert.Single(memberSession.GetActiveClubs(services, "Klub"));
            Assert.Single(memberSession.SearchAvailableEvents(services, "Dűne"));
            Registration reg = memberSession.RegisterForEvent(services, createdEvent.EventId);
            Assert.Single(memberSession.GetActiveOwnRegistrations(_data));
            memberSession.CancelRegistration(services, reg.RegistrationId);
            Assert.Empty(memberSession.GetActiveOwnRegistrations(_data));

            var adminSession = (AdminSession)_sessionManager.StartSession(UserRole.Admin);
            Assert.Single(adminSession.GetActiveBooks(services));
            adminSession.DeactivateBook(services, "B1");
            Assert.Empty(adminSession.GetActiveBooks(services));
        }
    }
}