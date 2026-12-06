using System;
using System.Collections.Generic;
using System.Linq;
using KkOR.Model;

namespace KkOR.Data
{
    internal static class DataValidator
    {
        public static void Validate(JsonData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            // 1. Listák ellenőrzése
            if (data.Categories == null ||
                data.Books == null ||
                data.Members == null ||
                data.Clubs == null ||
                data.Events == null ||
                data.Registrations == null ||
                data.Reviews == null)
            {
                throw new InvalidOperationException("Az adatállomány valamelyik listája hiányzik.");
            }

            // 2. Null elemek ellenőrzése
            if (data.Categories.Any(x => x == null) ||
                data.Books.Any(x => x == null) ||
                data.Members.Any(x => x == null) ||
                data.Clubs.Any(x => x == null) ||
                data.Events.Any(x => x == null) ||
                data.Registrations.Any(x => x == null) ||
                data.Reviews.Any(x => x == null))
            {
                throw new InvalidOperationException("Az adatállomány null elemet tartalmaz.");
            }

            // 3. Egyedi azonosítók ellenőrzése
            CheckUniqueIds(data.Categories, x => x.CategoryId, "Kategória");
            CheckUniqueIds(data.Books, x => x.BookId, "Könyv");
            CheckUniqueIds(data.Members, x => x.MemberId, "Tag");
            CheckUniqueIds(data.Clubs, x => x.ClubId, "Klub");
            CheckUniqueIds(data.Events, x => x.EventId, "Esemény");
            CheckUniqueIds(data.Registrations, x => x.RegistrationId, "Jelentkezés");
            CheckUniqueIds(data.Reviews, x => x.ReviewId, "Értékelés");

            // 4. Kategóriák ellenőrzése
            foreach (var category in data.Categories)
            {
                if (string.IsNullOrWhiteSpace(category.Name))
                    throw new InvalidOperationException(
                        $"A(z) {category.CategoryId} azonosítójú kategória neve üres.");
            }

            var categoryIds = new HashSet<string>(
                data.Categories.Select(x => x.CategoryId),
                StringComparer.OrdinalIgnoreCase);

            // 5. Tagok ellenőrzése
            foreach (var member in data.Members)
            {
                if (string.IsNullOrWhiteSpace(member.Name))
                    throw new InvalidOperationException(
                        $"A(z) {member.MemberId} azonosítójú tag neve üres.");

                if (string.IsNullOrWhiteSpace(member.Email))
                    throw new InvalidOperationException(
                        $"A(z) {member.MemberId} azonosítójú tag e-mail címe üres.");

                if (member.Role != "member" && member.Role != "club_leader")
                    throw new InvalidOperationException(
                        $"Ismeretlen szerepkör: {member.Role}");
            }

            var members = data.Members.ToDictionary(
                x => x.MemberId,
                StringComparer.OrdinalIgnoreCase);

            // 6. Könyvek ellenőrzése
            foreach (var book in data.Books)
            {
                if (!book.Validate())
                    throw new InvalidOperationException(
                        $"A(z) {book.BookId} azonosítójú könyv adatai érvénytelenek.");

                if (!categoryIds.Contains(book.CategoryId))
                    throw new InvalidOperationException(
                        $"A(z) {book.BookId} könyv nem létező kategóriára hivatkozik.");
            }

            var bookIds = new HashSet<string>(
                data.Books.Select(x => x.BookId),
                StringComparer.OrdinalIgnoreCase);

            // 7. Klubok ellenőrzése
            foreach (var club in data.Clubs)
            {
                if (string.IsNullOrWhiteSpace(club.Name))
                    throw new InvalidOperationException(
                        $"A(z) {club.ClubId} azonosítójú klub neve üres.");

                if (!categoryIds.Contains(club.CategoryId))
                    throw new InvalidOperationException(
                        $"A(z) {club.ClubId} klub nem létező kategóriára hivatkozik.");

                if (!members.TryGetValue(club.LeaderId, out var leader) ||
                    leader.Role != "club_leader")
                {
                    throw new InvalidOperationException(
                        $"A(z) {club.ClubId} klub vezetője nem létező vagy nem megfelelő szerepkörű tag.");
                }

                if (club.MemberIds == null)
                    throw new InvalidOperationException(
                        $"A(z) {club.ClubId} klub taglistája null.");

                var clubMemberIds = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                foreach (var memberId in club.MemberIds)
                {
                    if (string.IsNullOrWhiteSpace(memberId))
                        throw new InvalidOperationException(
                            $"A(z) {club.ClubId} klub üres tagazonosítót tartalmaz.");

                    if (!members.ContainsKey(memberId))
                        throw new InvalidOperationException(
                            $"A(z) {club.ClubId} klub nem létező tagra hivatkozik: {memberId}");

                    if (!clubMemberIds.Add(memberId))
                        throw new InvalidOperationException(
                            $"A(z) {club.ClubId} klubban duplikált tagazonosító található: {memberId}");
                }
            }

            // 8. Események ellenőrzése
            foreach (var ev in data.Events)
            {
                if (string.IsNullOrWhiteSpace(ev.EventId))
                    throw new InvalidOperationException("Egy esemény azonosítója üres.");

                if (!data.Clubs.Any(x =>
                    string.Equals(x.ClubId, ev.ClubId, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException(
                        $"A(z) {ev.EventId} esemény nem létező klubra hivatkozik.");
                }

                if (!bookIds.Contains(ev.BookId))
                    throw new InvalidOperationException(
                        $"A(z) {ev.EventId} esemény nem létező könyvre hivatkozik.");

                if (!ev.Validate() ||
                    ev.DateTime == default ||
                    ev.Deadline == default)
                {
                    throw new InvalidOperationException(
                        $"A(z) {ev.EventId} esemény adatai érvénytelenek.");
                }
            }

            var eventIds = new HashSet<string>(
                data.Events.Select(x => x.EventId),
                StringComparer.OrdinalIgnoreCase);

            // 9. Jelentkezések ellenőrzése
            var registrationPairs = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var registration in data.Registrations)
            {
                if (!eventIds.Contains(registration.EventId))
                    throw new InvalidOperationException(
                        $"A(z) {registration.RegistrationId} jelentkezés nem létező eseményre hivatkozik.");

                if (!members.ContainsKey(registration.MemberId))
                    throw new InvalidOperationException(
                        $"A(z) {registration.RegistrationId} jelentkezés nem létező tagra hivatkozik.");

                if (registration.RegisteredAt == default)
                    throw new InvalidOperationException(
                        $"A(z) {registration.RegistrationId} jelentkezés dátuma érvénytelen.");

                if (!Enum.IsDefined(typeof(RegistrationStatus), registration.Status))
                    throw new InvalidOperationException(
                        $"A(z) {registration.RegistrationId} jelentkezés státusza érvénytelen.");

                string pair = registration.EventId + "\0" + registration.MemberId;

                if (!registrationPairs.Add(pair))
                    throw new InvalidOperationException(
                        "Egy tag többször jelentkezett ugyanarra az eseményre.");
            }

            // 10. Eseménykapacitás ellenőrzése
            foreach (var ev in data.Events)
            {
                int confirmedCount = data.Registrations.Count(
                    x => string.Equals(x.EventId, ev.EventId, StringComparison.OrdinalIgnoreCase)
                         && x.Status == RegistrationStatus.Confirmed);

                if (confirmedCount > ev.MaxCapacity)
                    throw new InvalidOperationException(
                        $"A(z) {ev.EventId} esemény megerősített jelentkezéseinek száma meghaladja a kapacitást.");
            }

            // 11. Értékelések ellenőrzése
            foreach (var review in data.Reviews)
            {
                if (!bookIds.Contains(review.BookId))
                    throw new InvalidOperationException(
                        $"A(z) {review.ReviewId} értékelés nem létező könyvre hivatkozik.");

                if (!members.ContainsKey(review.MemberId))
                    throw new InvalidOperationException(
                        $"A(z) {review.ReviewId} értékelés nem létező tagra hivatkozik.");

                if (!review.ValidateRating())
                    throw new InvalidOperationException(
                        $"A(z) {review.ReviewId} értékelés pontszáma érvénytelen.");

                if (review.Comment == null || review.Timestamp == default)
                    throw new InvalidOperationException(
                        $"A(z) {review.ReviewId} értékelés adatai hiányosak.");
            }
        }

        private static void CheckUniqueIds<T>(
            IEnumerable<T> items,
            Func<T, string> getId,
            string entityName)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in items)
            {
                string id = getId(item);

                if (string.IsNullOrWhiteSpace(id))
                    throw new InvalidOperationException(
                        $"{entityName} azonosítója nem lehet üres.");

                if (!ids.Add(id))
                    throw new InvalidOperationException(
                        $"Duplikált {entityName} azonosító: {id}");
            }
        }
    }
}