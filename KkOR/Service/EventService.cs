using KkOR.Data;
using KkOR.Model;
using KkOR.Session;
using System;
using System.Linq;

namespace KkOR.Service
{
    public class EventService
    {
        private readonly DataStorage data;
        private readonly AuthorizationService? auth;

        public EventService(DataStorage data, AuthorizationService? auth = null)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.auth = auth;
        }

        public Event[] GetAllEvents() => data.Events.Values.ToArray();
        public Event? GetEventDetails(string eventId) => data.GetEventById(eventId);

        public Event[] SearchEvents(string query)
        {
            query = query.Trim();
            return data.Events.Values.Where(item =>
                item.EventId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.ClubId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.BookId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Location.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        public Event[] SearchEvents(Member member)
        {
            ArgumentNullException.ThrowIfNull(member);

            if (auth is not null)
            {
                Member activeMember = auth.RequireMember();
                if (!string.Equals(activeMember.MemberId, member.MemberId, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Csak a bejelentkezett tag eseményei kérdezhetők le.");
            }

            DateTime currentTime = DateTime.Now;
            return data.Events.Values.Where(ev =>
            {
                if (!ev.Active || ev.DateTime <= currentTime || ev.Deadline < currentTime)
                    return false;

                Club? club = data.GetClubById(ev.ClubId);
                return club is not null && club.MemberIds.Any(id =>
                    string.Equals(id, member.MemberId, StringComparison.OrdinalIgnoreCase));
            }).ToArray();
        }

        public Event CreateEvent(ClubLeader leader, string clubId, string bookId, string title,
            DateTime date, string location, int maxCapacity, DateTime deadline)
        {
            ArgumentNullException.ThrowIfNull(leader);
            if (string.IsNullOrWhiteSpace(clubId))
                throw new ArgumentException("A klub azonosítója nem lehet üres.", nameof(clubId));
            if (string.IsNullOrWhiteSpace(bookId))
                throw new ArgumentException("A könyv azonosítója nem lehet üres.", nameof(bookId));
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Az esemény megnevezése nem lehet üres.", nameof(title));
            if (string.IsNullOrWhiteSpace(location))
                throw new ArgumentException("A helyszín vagy online link nem lehet üres.", nameof(location));
            if (maxCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxCapacity), "A maximális létszámnak pozitív egész számnak kell lennie.");

            Club club = data.GetClubById(clubId)
                ?? throw new InvalidOperationException($"A klub nem található: {clubId}");

            if (auth is not null)
                auth.RequireLeaderOfClub(club);

            if (!string.Equals(club.LeaderId, leader.MemberId, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException($"Nincs vezetői jogosultságod a(z) '{club.Name}' ({club.ClubId}) klubhoz.");

            if (!club.Active)
                throw new InvalidOperationException("Inaktív klubban nem hozható létre új esemény.");

            Book book = data.GetBookById(bookId)
                ?? throw new InvalidOperationException($"A könyv nem található: {bookId}");
            if (!book.Active)
                throw new InvalidOperationException("Inaktív könyvhöz nem hozható létre új esemény.");

            DateTime now = DateTime.Now;
            if (date < now)
                throw new ArgumentException("Új esemény csak jelenlegi vagy későbbi időpontra hozható létre.", nameof(date));
            if (deadline < now)
                throw new ArgumentException("A jelentkezési határidő létrehozáskor még nem járhat le.", nameof(deadline));
            if (deadline >= date)
                throw new ArgumentException("A jelentkezési határidőnek meg kell előznie az esemény időpontját.", nameof(deadline));

            var ev = new Event
            {
                EventId = ServiceIdGenerator.Next(data.Events, "E"),
                ClubId = club.ClubId,
                BookId = book.BookId,
                Title = title.Trim(),
                DateTime = date,
                Location = location.Trim(),
                MaxCapacity = maxCapacity,
                Deadline = deadline,
                Active = true
            };

            data.Events[ev.EventId] = ev;
            return ev;
        }

        public void CancelEvent(ClubLeader leader, string eventId)
        {
            ArgumentNullException.ThrowIfNull(leader);
            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Az esemény azonosítója nem lehet üres.", nameof(eventId));

            Event ev = data.GetEventById(eventId)
                ?? throw new InvalidOperationException($"Az esemény nem található: {eventId}");
            Club club = data.GetClubById(ev.ClubId)
                ?? throw new InvalidOperationException($"A klub nem található: {ev.ClubId}");

            if (auth is not null)
                auth.RequireLeaderOfClub(club);

            if (!string.Equals(club.LeaderId, leader.MemberId, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException($"Nincs vezetői jogosultságod a(z) '{club.Name}' ({club.ClubId}) klub eseményéhez.");

            if (!ev.Active)
                throw new InvalidOperationException("Az esemény már le van mondva.");

            ev.Cancel();
        }
    }
}
