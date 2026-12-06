using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using KkOR.Data;
using KkOR.Model;
using KkOR.Service;
using KkOR.Session;
using Xunit;

namespace Tests
{
    public class LoadTests
    {
        [Fact]
        public void LoadTest_LargeDatasetLoadingSearchRegistrationAndStatistics_CompletesWithinBudget()
        {
            const int categoryCount = 20;
            const int bookCount = 1000;
            const int leaderCount = 50;
            const int memberCount = 1000;
            const int clubCount = 50;
            const int eventCount = 200;
            const int registrationsPerEvent = 25; // 5000 jelentkezés
            const int reviewCount = 3000;

            var categories = Enumerable.Range(1, categoryCount)
                .Select(i => new { CategoryId = $"CAT{i:D3}", Name = $"Kategória {i}", Active = true })
                .ToArray();

            var books = Enumerable.Range(1, bookCount)
                .Select(i => new
                {
                    BookId = $"B{i:D4}",
                    Title = $"Könyv Cím {i}",
                    Author = $"Szerző {(i % 100) + 1}",
                    Isbn = $"97896300{i:D5}",
                    PublishedYear = 1950 + (i % 75),
                    CategoryId = $"CAT{(i % categoryCount) + 1:D3}",
                    Active = true
                })
                .ToArray();

            var members = Enumerable.Range(1, leaderCount)
                .Select(i => new
                {
                    MemberId = $"L{i:D4}",
                    Name = $"Vezető {i}",
                    Email = $"leader{i}@test.hu",
                    Role = "club_leader"
                })
                .Concat(Enumerable.Range(1, memberCount).Select(i => new
                {
                    MemberId = $"M{i:D4}",
                    Name = $"Tag {i}",
                    Email = $"member{i}@test.hu",
                    Role = "member"
                }))
                .ToArray();

            var clubs = Enumerable.Range(1, clubCount)
                .Select(i => new
                {
                    ClubId = $"C{i:D3}",
                    Name = $"Klub {i}",
                    Description = $"Leírás {i}",
                    CategoryId = $"CAT{(i % categoryCount) + 1:D3}",
                    LeaderId = $"L{i:D4}",
                    MemberIds = Enumerable.Range(1, 30).Select(m => $"M{(((i - 1) * 15 + m - 1) % memberCount) + 1:D4}").Distinct().ToArray(),
                    Active = true
                })
                .ToArray();

            DateTime baseNow = DateTime.Now;
            var events = Enumerable.Range(1, eventCount)
                .Select(i => new
                {
                    EventId = $"E{i:D4}",
                    ClubId = $"C{(i % clubCount) + 1:D3}",
                    BookId = $"B{(i % bookCount) + 1:D4}",
                    Title = $"Esemény {i}",
                    DateTime = baseNow.AddDays(10 + (i % 30)),
                    Location = $"Terem {(i % 10) + 1}",
                    MaxCapacity = 20,
                    Deadline = baseNow.AddDays(5 + (i % 5)),
                    Active = true
                })
                .ToArray();

            var registrations = new List<object>(eventCount * registrationsPerEvent);
            int regIndex = 1;
            for (int e = 0; e < eventCount; e++)
            {
                var clubMembers = clubs[e % clubCount].MemberIds;
                for (int r = 0; r < registrationsPerEvent; r++)
                {
                    registrations.Add(new
                    {
                        RegistrationId = $"REG{regIndex:D5}",
                        EventId = events[e].EventId,
                        MemberId = clubMembers[r],
                        RegisteredAt = baseNow.AddMinutes(-10000 + regIndex),
                        Status = r < 20 ? "confirmed" : "waitlisted"
                    });
                    regIndex++;
                }
            }

            // Egyedi (BookId, MemberId) párok az értékelésekhez
            var reviews = Enumerable.Range(0, reviewCount)
                .Select(i => new
                {
                    ReviewId = $"REV{i + 1:D5}",
                    BookId = $"B{(i % bookCount) + 1:D4}",
                    MemberId = $"M{((i / bookCount) % memberCount) + 1:D4}",
                    Rating = (i % 10) + 1,
                    Comment = $"Vélemény szöveg {i + 1}",
                    Timestamp = baseNow.AddDays(-(i % 20))
                })
                .ToArray();

            string largeJson = JsonSerializer.Serialize(new
            {
                Categories = categories,
                Books = books,
                Members = members,
                Clubs = clubs,
                Events = events,
                Registrations = registrations,
                Reviews = reviews
            });

            var sw = Stopwatch.StartNew();

            // 1. Tömeges JSON betöltés + validálás
            DataStorage data = new DataLoader().LoadFrom(largeJson);
            long loadMs = sw.ElapsedMilliseconds;

            Assert.Equal(bookCount, data.Books.Count);
            Assert.Equal(leaderCount + memberCount, data.Members.Count);
            Assert.Equal(eventCount * registrationsPerEvent, data.Registrations.Count);
            Assert.Equal(reviewCount, data.Reviews.Count);

            var sessionManager = new SessionManager(data);
            var auth = new AuthorizationService(sessionManager);
            var services = new ServiceRegistry(data, auth);

            // 2. Tömeges keresés és jelentkezés/lemondás (várólista előléptetéssel)
            var memberSession = (MemberSession)sessionManager.StartSession(UserRole.Member, "M0001");
            for (int i = 0; i < 100; i++)
            {
                Assert.NotEmpty(memberSession.SearchBooks(services, "Könyv Cím 50"));
                _ = memberSession.SearchAvailableEvents(services);
            }

            // Új esemény létrehozása és 100 párhuzamos/egymás utáni jelentkezés + lemondás
            var leaderSession = (LeaderSession)sessionManager.StartSession(UserRole.Leader, "L0001");
            Event stressEvent = leaderSession.CreateEvent(services, "C001", "B0001", "Terheléses Est",
                baseNow.AddDays(20), "Nagyterem", 10, baseNow.AddDays(10));

            var club1Members = data.GetClubById("C001")!.MemberIds;
            var createdRegs = new List<Registration>();
            foreach (string memberId in club1Members)
            {
                sessionManager.StartSession(UserRole.Member, memberId);
                createdRegs.Add(services.Registrations.Register(data.GetMemberById(memberId)!, stressEvent.EventId));
            }

            // Első 5 confirmed lemondása -> 5 waitlisted automatikus előléptetése
            for (int i = 0; i < 5; i++)
            {
                sessionManager.StartSession(UserRole.Member, createdRegs[i].MemberId);
                services.Registrations.CancelRegistration(data.GetMemberById(createdRegs[i].MemberId)!, createdRegs[i].RegistrationId);
            }
            Assert.Equal(10, data.Registrations.Values.Count(r => r.EventId == stressEvent.EventId && r.Status == RegistrationStatus.Confirmed));

            // 3. Statisztika generálás az összes adaton
            var adminSession = (AdminSession)sessionManager.StartSession(UserRole.Admin);
            Statistics stats = adminSession.GenerateStatistics(services, baseNow.AddDays(-30), baseNow.AddDays(60));
            sw.Stop();

            Assert.Equal(clubCount, stats.ClubActivities.Length);
            Assert.Equal(5, stats.TopRatedBooks.Length);
            Assert.True(loadMs < 5000, $"A betöltés és validáció túl lassú volt: {loadMs} ms");
            Assert.True(sw.ElapsedMilliseconds < 10000, $"A teljes terheléses teszt túl lassú volt: {sw.ElapsedMilliseconds} ms");
        }
    }
}
