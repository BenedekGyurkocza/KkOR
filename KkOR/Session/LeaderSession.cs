using System;
using System.Linq;
using KkOR.Data;
using KkOR.Model;
using KkOR.Service;

namespace KkOR.Session
{
    public class LeaderSession : Session
    {
        public ClubLeader ClubLeader { get; }

        public LeaderSession(ClubLeader clubLeader)
        {
            ClubLeader = clubLeader;
        }

        public Club[] GetOwnClubs(ServiceRegistry services)
        {
            ArgumentNullException.ThrowIfNull(services);

            // kikeressük az összes klubból azokat, amiket a belépett klubvezető vezet
            return services.Clubs.GetAllClubs()
                .Where(c => string.Equals(c.LeaderId, ClubLeader.MemberId, StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }

        public Club[] GetOwnActiveClubs(ServiceRegistry services)
        {
            ArgumentNullException.ThrowIfNull(services);

            // lekérjük az aktív klubokat, és kiszűrjük azokat, amik más vezetőhöz tartoznak
            return services.Clubs.GetActiveClubs()
                .Where(c => string.Equals(c.LeaderId, ClubLeader.MemberId, StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }

        public Event[] GetOwnClubEvents(ServiceRegistry services, bool activeOnly = false)
        {
            ArgumentNullException.ThrowIfNull(services);

            // összegyűjtjük a saját klubok azonosítóit, hogy kiszűrjük a más klubokhoz tartozó eseményeket
            var ownClubIds = GetOwnClubs(services)
                .Select(c => c.ClubId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // kikeressük a saját klubok eseményeit, igény esetén elhagyva az inaktívakat
            return services.Events.GetAllEvents()
                .Where(e => ownClubIds.Contains(e.ClubId) && (!activeOnly || e.Active))
                .ToArray();
        }

        public Book[] GetActiveBooks(ServiceRegistry services)
        {
            ArgumentNullException.ThrowIfNull(services);

            // kikeressük a könyveket és kiszedjük az inaktívakat (eseményhez csak aktív könyv választható)
            return services.Books.GetAllBooks()
                .Where(b => b.Active)
                .ToArray();
        }

        public Club CreateClub(ServiceRegistry services, DataStorage data, string name, string description, string categoryId)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(data);

            // megkeressük a kategóriát, majd létrehozzuk a klubot a vezető nevében
            Category category = data.GetCategoryById(categoryId)
                ?? throw new InvalidOperationException($"A kategória nem található: {categoryId}");

            return services.Clubs.CreateClub(ClubLeader, name, description, category);
        }

        public void DeactivateClub(ServiceRegistry services, string clubId)
        {
            ArgumentNullException.ThrowIfNull(services);

            // inaktiváljuk a vezető saját klubját
            services.Clubs.DeactivateClub(ClubLeader, clubId);
        }

        public Event CreateEvent(ServiceRegistry services, string clubId, string bookId, string title,
            DateTime date, string location, int maxCapacity, DateTime deadline)
        {
            ArgumentNullException.ThrowIfNull(services);

            // létrehozzuk az új eseményt a vezető saját klubjában
            return services.Events.CreateEvent(ClubLeader, clubId, bookId, title, date, location, maxCapacity, deadline);
        }

        public void CancelEvent(ServiceRegistry services, string eventId)
        {
            ArgumentNullException.ThrowIfNull(services);

            // lemondjuk a vezető saját klubjához tartozó eseményt
            services.Events.CancelEvent(ClubLeader, eventId);
        }
    }
}
