using System;
using System.Linq;
using KkOR.Data;
using KkOR.Model;
using KkOR.Service;

namespace KkOR.Session
{
    public class MemberSession : Session
    {
        public Member Member { get; }

        public MemberSession(Member member)
        {
            Member = member;
        }

        public Club[] GetActiveClubs(ServiceRegistry services, string query = "")
        {
            ArgumentNullException.ThrowIfNull(services);

            // ha nincs keresőszó, az összes aktív klubot lekérjük
            if (string.IsNullOrWhiteSpace(query))
                return services.Clubs.GetActiveClubs();

            // kikeressük a kulcsszóra illeszkedő klubokat, és kiszűrjük az inaktívakat
            return services.Clubs.SearchClubs(query)
                .Where(c => c.Active)
                .ToArray();
        }

        public void JoinClub(ServiceRegistry services, string clubId)
        {
            ArgumentNullException.ThrowIfNull(services);

            // csatlakoztatjuk a belépett tagot a kiválasztott klubhoz
            services.Clubs.JoinClub(Member, clubId);
        }

        public Event[] SearchAvailableEvents(ServiceRegistry services, string query = "")
        {
            ArgumentNullException.ThrowIfNull(services);

            // kikeressük a tag számára elérhető (aktív, jövőbeli, nem lejárt, saját klubos) eseményeket
            Event[] available = services.Events.SearchEvents(Member);
            if (string.IsNullOrWhiteSpace(query))
                return available;

            // kitöröljük/kiszűrjük azokat az eseményeket, amik nem egyeznek a keresőszóval
            return available.Where(ev =>
                ev.EventId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                ev.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                ev.Location.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                ev.BookId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                ev.ClubId.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        public Registration RegisterForEvent(ServiceRegistry services, string eventId)
        {
            ArgumentNullException.ThrowIfNull(services);

            // jelentkeztetjük a tagot a kiválasztott eseményre
            return services.Registrations.Register(Member, eventId);
        }

        public Registration[] GetActiveOwnRegistrations(DataStorage data)
        {
            ArgumentNullException.ThrowIfNull(data);

            // kikeressük a tag saját jelentkezéseit, és kiszűrjük a már lemondottakat
            return data.Registrations.Values
                .Where(r => string.Equals(r.MemberId, Member.MemberId, StringComparison.OrdinalIgnoreCase)
                    && r.Status != RegistrationStatus.Cancelled)
                .ToArray();
        }

        public void CancelRegistration(ServiceRegistry services, string registrationId)
        {
            ArgumentNullException.ThrowIfNull(services);

            // lemondjuk a tag kiválasztott jelentkezését
            services.Registrations.CancelRegistration(Member, registrationId);
        }

        public Review CreateReview(ServiceRegistry services, string bookId, int rating, string comment)
        {
            ArgumentNullException.ThrowIfNull(services);

            // létrehozzuk az új értékelést a belépett tag nevében
            return services.Reviews.CreateReview(Member, bookId, rating, comment);
        }

        public Review[] GetOwnReviews(ServiceRegistry services)
        {
            ArgumentNullException.ThrowIfNull(services);

            // kikeressük az értékelések közül azokat, amik a belépett taghoz tartoznak
            return services.Reviews.GetAllReviews()
                .Where(r => string.Equals(r.MemberId, Member.MemberId, StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }

        public void UpdateReview(ServiceRegistry services, string reviewId, int rating, string comment)
        {
            ArgumentNullException.ThrowIfNull(services);

            // frissítjük a tag saját értékelését
            services.Reviews.UpdateReview(Member, reviewId, rating, comment);
        }
    }
}
