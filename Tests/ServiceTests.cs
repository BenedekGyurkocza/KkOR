using System;
using System.Linq;
using KkOR.Data;
using KkOR.Model;
using KkOR.Service;
using KkOR.Session;
using Xunit;

namespace Tests
{
    public class ServiceTests
    {
        private readonly DataStorage _data;
        private readonly SessionManager _sessionManager;
        private readonly AuthorizationService _auth;
        private readonly ServiceRegistry _services;
        private readonly Category _activeCategory;
        private readonly Category _inactiveCategory;
        private readonly ClubLeader _leader;
        private readonly ClubLeader _otherLeader;
        private readonly Member _member1;
        private readonly Member _member2;
        private readonly Member _member3;

        public ServiceTests()
        {
            _data = new DataStorage();

            _activeCategory = new Category { CategoryId = "CAT01", Name = "Sci-Fi", Active = true };
            _inactiveCategory = new Category { CategoryId = "CAT02", Name = "Régi", Active = false };
            _data.Categories["CAT01"] = _activeCategory;
            _data.Categories["CAT02"] = _inactiveCategory;

            _leader = new ClubLeader { MemberId = "M001", Name = "Vezető", Email = "v@test.hu", Role = "club_leader" };
            _otherLeader = new ClubLeader { MemberId = "M005", Name = "Másik Vezető", Email = "v2@test.hu", Role = "club_leader" };
            _member1 = new Member { MemberId = "M002", Name = "Tag 1", Email = "t1@test.hu", Role = "member" };
            _member2 = new Member { MemberId = "M003", Name = "Tag 2", Email = "t2@test.hu", Role = "member" };
            _member3 = new Member { MemberId = "M004", Name = "Tag 3", Email = "t3@test.hu", Role = "member" };

            _data.Members["M001"] = _leader;
            _data.Members["M005"] = _otherLeader;
            _data.Members["M002"] = _member1;
            _data.Members["M003"] = _member2;
            _data.Members["M004"] = _member3;

            _sessionManager = new SessionManager(_data);
            _auth = new AuthorizationService(_sessionManager);
            _services = new ServiceRegistry(_data, _auth);
        }

        [Fact]
        public void BookService_AddUpdateDeactivate_RequiresAdminAndPreservesRecord()
        {
            _sessionManager.StartSession(UserRole.Member, "M002");
            Assert.Throws<UnauthorizedAccessException>(() =>
                _services.Books.AddBook("Dűne", "Frank Herbert", "9789630599999", 1965, _activeCategory));

            _sessionManager.StartSession(UserRole.Admin);
            _services.Books.AddBook("Dűne", "Frank Herbert", "9789630599999", 1965, _activeCategory);

            Book created = Assert.Single(_services.Books.GetAllBooks());
            Assert.True(created.Active);
            Assert.Equal("Dűne", created.Title);

            _services.Books.UpdateBook(created.BookId, "Dűne (új)", "Frank Herbert", "9789630599999", 1966, _activeCategory);
            Assert.Equal("Dűne (új)", created.Title);
            Assert.Equal(1966, created.PublishedYear);

            _services.Books.DeactivateBook(created.BookId);
            Assert.False(created.Active);
            Assert.NotNull(_services.Books.GetBookDetails(created.BookId));
            Assert.Throws<InvalidOperationException>(() => _services.Books.DeactivateBook(created.BookId));
        }

        [Fact]
        public void BookService_AddBookWithInactiveCategory_Throws()
        {
            _sessionManager.StartSession(UserRole.Admin);

            Assert.Throws<InvalidOperationException>(
                () => _services.Books.AddBook("Cím", "Szerző", "123", 2020, _inactiveCategory));
        }

        [Fact]
        public void ClubService_CreateJoinDeactivate_EnforcesRolesAndOwnership()
        {
            _sessionManager.StartSession(UserRole.Leader, "M001");
            Club club = _services.Clubs.CreateClub(_leader, "Sci-Fi Klub", "Leírás", _activeCategory);
            Assert.Equal("M001", club.LeaderId);
            Assert.Single(_services.Clubs.GetActiveClubs());

            _sessionManager.StartSession(UserRole.Member, "M002");
            _services.Clubs.JoinClub(_member1, club.ClubId);
            Assert.Contains("M002", club.MemberIds);
            Assert.Throws<InvalidOperationException>(() => _services.Clubs.JoinClub(_member1, club.ClubId));

            _sessionManager.StartSession(UserRole.Leader, "M005");
            Assert.Throws<UnauthorizedAccessException>(() => _services.Clubs.DeactivateClub(_otherLeader, club.ClubId));

            _sessionManager.StartSession(UserRole.Leader, "M001");
            _services.Clubs.DeactivateClub(_leader, club.ClubId);
            Assert.False(club.Active);
            Assert.Empty(_services.Clubs.GetActiveClubs());

            _sessionManager.StartSession(UserRole.Member, "M003");
            Assert.Throws<InvalidOperationException>(() => _services.Clubs.JoinClub(_member2, club.ClubId));
        }

        [Fact]
        public void EventService_CreateSearchAndCancel_EnforcesRulesAndOwnership()
        {
            _sessionManager.StartSession(UserRole.Admin);
            _services.Books.AddBook("Dűne", "Frank Herbert", "9789630599999", 1965, _activeCategory);
            string bookId = _services.Books.GetAllBooks()[0].BookId;

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Club club = _services.Clubs.CreateClub(_leader, "Sci-Fi Klub", "Leírás", _activeCategory);

            _sessionManager.StartSession(UserRole.Member, "M002");
            _services.Clubs.JoinClub(_member1, club.ClubId);

            DateTime futureEvent = DateTime.Now.AddDays(10);
            DateTime futureDeadline = DateTime.Now.AddDays(5);

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Event ev = _services.Events.CreateEvent(_leader, club.ClubId, bookId, "Olvasóest", futureEvent, "Könyvtár", 2, futureDeadline);
            Assert.True(ev.Active);

            _sessionManager.StartSession(UserRole.Member, "M002");
            Assert.Single(_services.Events.SearchEvents(_member1));
            _sessionManager.StartSession(UserRole.Member, "M004");
            Assert.Empty(_services.Events.SearchEvents(_member3));

            _sessionManager.StartSession(UserRole.Leader, "M005");
            Assert.Throws<UnauthorizedAccessException>(() => _services.Events.CancelEvent(_otherLeader, ev.EventId));

            _sessionManager.StartSession(UserRole.Leader, "M001");
            _services.Events.CancelEvent(_leader, ev.EventId);
            Assert.False(ev.Active);
            Assert.Throws<InvalidOperationException>(() => _services.Events.CancelEvent(_leader, ev.EventId));
        }

        [Fact]
        public void EventService_CreateEvent_RejectsPastOrInactiveClubOrBook()
        {
            _sessionManager.StartSession(UserRole.Admin);
            _services.Books.AddBook("Aktív Könyv", "Szerző", "111", 2000, _activeCategory);
            string activeBookId = _services.Books.GetAllBooks()[0].BookId;
            _services.Books.AddBook("Inaktív Könyv", "Szerző", "222", 2001, _activeCategory);
            string inactiveBookId = _services.Books.GetAllBooks().First(b => b.BookId != activeBookId).BookId;
            _services.Books.DeactivateBook(inactiveBookId);

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Club activeClub = _services.Clubs.CreateClub(_leader, "Aktív Klub", "Leírás", _activeCategory);
            Club inactiveClub = _services.Clubs.CreateClub(_leader, "Inaktív Klub", "Leírás", _activeCategory);
            _services.Clubs.DeactivateClub(_leader, inactiveClub.ClubId);

            DateTime future = DateTime.Now.AddDays(5);
            DateTime deadline = DateTime.Now.AddDays(2);

            Assert.Throws<InvalidOperationException>(() =>
                _services.Events.CreateEvent(_leader, inactiveClub.ClubId, activeBookId, "Est", future, "Online", 5, deadline));
            Assert.Throws<InvalidOperationException>(() =>
                _services.Events.CreateEvent(_leader, activeClub.ClubId, inactiveBookId, "Est", future, "Online", 5, deadline));
            Assert.Throws<ArgumentException>(() =>
                _services.Events.CreateEvent(_leader, activeClub.ClubId, activeBookId, "Est", DateTime.Now.AddDays(-1), "Online", 5, deadline));
            Assert.Throws<ArgumentException>(() =>
                _services.Events.CreateEvent(_leader, activeClub.ClubId, activeBookId, "Est", future, "Online", 5, future.AddHours(1)));
            Assert.Throws<ArgumentException>(() =>
                _services.Events.CreateEvent(_leader, activeClub.ClubId, activeBookId, "Est", future, "Online", 5, DateTime.Now.AddHours(-1)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _services.Events.CreateEvent(_leader, activeClub.ClubId, activeBookId, "Est", future, "Online", 0, deadline));
        }

        [Fact]
        public void RegistrationService_WaitlistAndPromotion_WorksInFifoOrder()
        {
            _sessionManager.StartSession(UserRole.Admin);
            _services.Books.AddBook("Dűne", "Frank Herbert", "9789630599999", 1965, _activeCategory);
            string bookId = _services.Books.GetAllBooks()[0].BookId;

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Club club = _services.Clubs.CreateClub(_leader, "Sci-Fi Klub", "Leírás", _activeCategory);

            _sessionManager.StartSession(UserRole.Member, "M002");
            _services.Clubs.JoinClub(_member1, club.ClubId);
            _sessionManager.StartSession(UserRole.Member, "M003");
            _services.Clubs.JoinClub(_member2, club.ClubId);

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Event ev = _services.Events.CreateEvent(_leader, club.ClubId, bookId, "Est", DateTime.Now.AddDays(10), "Könyvtár", 1, DateTime.Now.AddDays(5));

            _sessionManager.StartSession(UserRole.Member, "M002");
            Registration r1 = _services.Registrations.Register(_member1, ev.EventId);
            Assert.Throws<InvalidOperationException>(() => _services.Registrations.Register(_member1, ev.EventId));

            _sessionManager.StartSession(UserRole.Member, "M003");
            Registration r2 = _services.Registrations.Register(_member2, ev.EventId);

            _sessionManager.StartSession(UserRole.Member, "M004");
            Assert.Throws<UnauthorizedAccessException>(() => _services.Registrations.Register(_member3, ev.EventId));

            Assert.Equal(RegistrationStatus.Confirmed, r1.Status);
            Assert.Equal(RegistrationStatus.Waitlisted, r2.Status);

            _sessionManager.StartSession(UserRole.Member, "M002");
            _services.Registrations.CancelRegistration(_member1, r1.RegistrationId);

            Assert.Equal(RegistrationStatus.Cancelled, r1.Status);
            Assert.Equal(RegistrationStatus.Confirmed, r2.Status);
        }

        [Fact]
        public void RegistrationService_CancelledEvent_DoesNotPromoteWaitlisted()
        {
            _sessionManager.StartSession(UserRole.Admin);
            _services.Books.AddBook("Dűne", "Frank Herbert", "9789630599999", 1965, _activeCategory);
            string bookId = _services.Books.GetAllBooks()[0].BookId;

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Club club = _services.Clubs.CreateClub(_leader, "Sci-Fi Klub", "Leírás", _activeCategory);

            _sessionManager.StartSession(UserRole.Member, "M002");
            _services.Clubs.JoinClub(_member1, club.ClubId);
            _sessionManager.StartSession(UserRole.Member, "M003");
            _services.Clubs.JoinClub(_member2, club.ClubId);

            _sessionManager.StartSession(UserRole.Leader, "M001");
            Event ev = _services.Events.CreateEvent(_leader, club.ClubId, bookId, "Est", DateTime.Now.AddDays(10), "Könyvtár", 1, DateTime.Now.AddDays(5));

            _sessionManager.StartSession(UserRole.Member, "M002");
            Registration r1 = _services.Registrations.Register(_member1, ev.EventId);
            _sessionManager.StartSession(UserRole.Member, "M003");
            Registration r2 = _services.Registrations.Register(_member2, ev.EventId);

            _sessionManager.StartSession(UserRole.Leader, "M001");
            _services.Events.CancelEvent(_leader, ev.EventId);

            _sessionManager.StartSession(UserRole.Member, "M002");
            _services.Registrations.CancelRegistration(_member1, r1.RegistrationId);

            Assert.Equal(RegistrationStatus.Cancelled, r1.Status);
            Assert.Equal(RegistrationStatus.Waitlisted, r2.Status);
        }

        [Fact]
        public void ReviewService_CreateAndUpdate_EnforcesSingleReviewPerBookAndOwnership()
        {
            _sessionManager.StartSession(UserRole.Admin);
            _services.Books.AddBook("Dűne", "Frank Herbert", "9789630599999", 1965, _activeCategory);
            string bookId = _services.Books.GetAllBooks()[0].BookId;

            _sessionManager.StartSession(UserRole.Member, "M002");
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _services.Reviews.CreateReview(_member1, bookId, 11, "Túl magas"));

            Review review = _services.Reviews.CreateReview(_member1, bookId, 8, "Jó könyv");
            Assert.Single(_data.Reviews.Values, r => r.BookId == bookId);

            Assert.Throws<InvalidOperationException>(() =>
                _services.Reviews.CreateReview(_member1, bookId, 9, "Dupla"));

            _sessionManager.StartSession(UserRole.Member, "M003");
            Assert.Throws<UnauthorizedAccessException>(() =>
                _services.Reviews.UpdateReview(_member2, review.ReviewId, 1, "Idegen"));

            _sessionManager.StartSession(UserRole.Member, "M002");
            _services.Reviews.UpdateReview(_member1, review.ReviewId, 10, "Még jobb!");
            Assert.Single(_data.Reviews.Values, r => r.BookId == bookId);
            Assert.Equal(10, review.Rating);
            Assert.Equal("Még jobb!", review.Comment);
        }

        [Fact]
        public void StatisticsService_RequiresAdminAndGeneratesClubActivityAndTop5Books()
        {
            _data.Clubs["C1"] = new Club { ClubId = "C1", Name = "Első", Active = true };
            _data.Clubs["C2"] = new Club { ClubId = "C2", Name = "Második", Active = true };

            _data.Events["E1"] = new Event { EventId = "E1", ClubId = "C1", DateTime = new DateTime(2026, 11, 10, 18, 0, 0), Active = true };
            _data.Events["E2"] = new Event { EventId = "E2", ClubId = "C2", DateTime = new DateTime(2026, 11, 15, 18, 0, 0), Active = true };
            _data.Events["E3"] = new Event { EventId = "E3", ClubId = "C2", DateTime = new DateTime(2026, 11, 20, 18, 0, 0), Active = false };

            _data.Registrations["R1"] = new Registration { RegistrationId = "R1", EventId = "E1", Status = RegistrationStatus.Confirmed };
            _data.Registrations["R2"] = new Registration { RegistrationId = "R2", EventId = "E1", Status = RegistrationStatus.Confirmed };
            _data.Registrations["R3"] = new Registration { RegistrationId = "R3", EventId = "E2", Status = RegistrationStatus.Confirmed };
            _data.Registrations["R4"] = new Registration { RegistrationId = "R4", EventId = "E3", Status = RegistrationStatus.Confirmed };

            for (int i = 1; i <= 6; i++)
            {
                _data.Books[$"B{i}"] = new Book { BookId = $"B{i}", Title = $"Book {i}", Active = true };
            }
            _data.Reviews["RV1"] = new Review { ReviewId = "RV1", BookId = "B1", Rating = 9, Timestamp = new DateTime(2026, 11, 5) };
            _data.Reviews["RV2"] = new Review { ReviewId = "RV2", BookId = "B2", Rating = 9, Timestamp = new DateTime(2026, 11, 5) };
            _data.Reviews["RV3"] = new Review { ReviewId = "RV3", BookId = "B2", Rating = 9, Timestamp = new DateTime(2026, 11, 6) };
            _data.Reviews["RV4"] = new Review { ReviewId = "RV4", BookId = "B3", Rating = 10, Timestamp = new DateTime(2026, 11, 7) };
            _data.Reviews["RV5"] = new Review { ReviewId = "RV5", BookId = "B4", Rating = 8, Timestamp = new DateTime(2026, 11, 8) };
            _data.Reviews["RV6"] = new Review { ReviewId = "RV6", BookId = "B5", Rating = 7, Timestamp = new DateTime(2026, 11, 9) };
            _data.Reviews["RV7"] = new Review { ReviewId = "RV7", BookId = "B6", Rating = 6, Timestamp = new DateTime(2026, 11, 10) };

            _sessionManager.StartSession(UserRole.Member, "M002");
            Assert.Throws<UnauthorizedAccessException>(() =>
                _services.Statistics.GenerateStatistics(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30)));

            _sessionManager.StartSession(UserRole.Admin);
            Statistics stats = _services.Statistics.GenerateStatistics(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));

            Assert.Equal(2, stats.ClubActivities.Length);
            Assert.Equal("C1", stats.ClubActivities[0].Club.ClubId);
            Assert.Equal(2, stats.ClubActivities[0].ConfirmedRegistrationsCount);
            Assert.Equal("C2", stats.ClubActivities[1].Club.ClubId);
            Assert.Equal(1, stats.ClubActivities[1].ConfirmedRegistrationsCount);

            Assert.Equal(5, stats.TopRatedBooks.Length);
            Assert.Equal("B3", stats.TopRatedBooks[0].Book.BookId);
            Assert.Equal("B2", stats.TopRatedBooks[1].Book.BookId);
            Assert.Equal("B1", stats.TopRatedBooks[2].Book.BookId);
        }
    }
}
