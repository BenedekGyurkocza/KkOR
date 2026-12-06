using KkOR.Data;
using KkOR.Model;
using KkOR.Session;
using System;
using System.Collections.Generic;
using System.Linq;

namespace KkOR.Service
{
    public class StatisticsService
    {
        private readonly DataStorage data;
        private readonly AuthorizationService? auth;

        public StatisticsService(DataStorage data, AuthorizationService? auth = null)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.auth = auth;
        }

        public Statistics GenerateStatistics(DateTime startDate, DateTime endDate)
        {
            auth?.RequireAdmin();

            return new Statistics
            {
                StartDate = startDate,
                EndDate = endDate,
                ClubActivities = GetClubActivity(startDate, endDate),
                TopRatedBooks = GetTopRatedBooks(startDate, endDate)
            };
        }

        public (Club Club, int ConfirmedRegistrationsCount)[] GetClubActivity(DateTime startDate, DateTime endDate)
        {
            auth?.RequireAdmin();
            if (startDate > endDate)
                throw new ArgumentException("A kezdő dátum nem lehet későbbi a záró dátumnál.");

            DateTime to = endDate.TimeOfDay == TimeSpan.Zero
                ? endDate.Date.AddDays(1).AddTicks(-1)
                : endDate;

            Dictionary<string, int> confirmedCountsByEvent = data.Registrations.Values
                .Where(r => r.Status == RegistrationStatus.Confirmed)
                .GroupBy(r => r.EventId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

            var clubTotals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (Event ev in data.Events.Values)
            {
                if (!ev.Active || ev.DateTime < startDate || ev.DateTime > to)
                    continue;

                int eventConfirmed = confirmedCountsByEvent.GetValueOrDefault(ev.EventId);
                clubTotals[ev.ClubId] = clubTotals.GetValueOrDefault(ev.ClubId) + eventConfirmed;
            }

            return clubTotals
                .Select(kvp => (Club: data.GetClubById(kvp.Key), Count: kvp.Value))
                .Where(item => item.Club is not null)
                .Select(item => (item.Club!, item.Count))
                .OrderByDescending(stat => stat.Item2)
                .ThenBy(stat => stat.Item1.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public (Book Book, double AverageRating, int ReviewCount)[] GetTopRatedBooks(DateTime startDate, DateTime endDate)
        {
            auth?.RequireAdmin();
            if (startDate > endDate)
                throw new ArgumentException("A kezdő dátum nem lehet későbbi a záró dátumnál.");

            DateTime to = endDate.TimeOfDay == TimeSpan.Zero
                ? endDate.Date.AddDays(1).AddTicks(-1)
                : endDate;

            return data.Reviews.Values
                .Where(r => r.Timestamp >= startDate && r.Timestamp <= to)
                .GroupBy(r => r.BookId, StringComparer.OrdinalIgnoreCase)
                .Select(group =>
                {
                    Book? book = data.GetBookById(group.Key);
                    if (book is null)
                        return ((Book Book, double AverageRating, int ReviewCount)?)null;

                    return (book, group.Average(r => r.Rating), group.Count());
                })
                .Where(stat => stat.HasValue)
                .Select(stat => stat!.Value)
                .OrderByDescending(stat => stat.AverageRating)
                .ThenByDescending(stat => stat.ReviewCount)
                .ThenBy(stat => stat.Book.Title, StringComparer.OrdinalIgnoreCase)
                .Take(5)
                .ToArray();
        }
    }
}
