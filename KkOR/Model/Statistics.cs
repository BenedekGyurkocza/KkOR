using System;

namespace KkOR.Model
{
    public class Statistics
    {
        public DateTime StartDate { get; init; }
        public DateTime EndDate { get; init; }
        public (Club Club, int ConfirmedRegistrationsCount)[] ClubActivities { get; init; } =
            Array.Empty<(Club Club, int ConfirmedRegistrationsCount)>();
        public (Book Book, double AverageRating, int ReviewCount)[] TopRatedBooks { get; init; } =
            Array.Empty<(Book Book, double AverageRating, int ReviewCount)>();
    }
}
