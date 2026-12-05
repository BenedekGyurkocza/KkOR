using System;
using System.Collections.Generic;
using System.Linq;

namespace KkOR.Model
{
    public class Event
    {
        public string EventId { get; set; } = "";
        public string ClubId { get; set; } = "";
        public string BookId { get; set; } = "";
        public string Title { get; set; } = "";
        public DateTime DateTime { get; set; }
        public string Location { get; set; } = "";
        public int MaxCapacity { get; set; }
        public DateTime Deadline { get; set; }
        public bool Active { get; set; }

        public bool HasAvailableCapacity() => Active && MaxCapacity > 0;

        public bool HasAvailableCapacity(int confirmedCount) =>
            Active && MaxCapacity > 0 && confirmedCount < MaxCapacity;

        public void PromoteNextWaitlisted()
        {
            // A globális Registration rekordokat a RegistrationService kezeli.
        }

        public Registration? PromoteNextWaitlisted(IEnumerable<Registration> eventRegistrations)
        {
            ArgumentNullException.ThrowIfNull(eventRegistrations);
            if (!Active)
                return null;

            Registration? next = eventRegistrations
                .Where(r => string.Equals(r.EventId, EventId, StringComparison.OrdinalIgnoreCase)
                    && r.Status == RegistrationStatus.Waitlisted)
                .OrderBy(r => r.RegisteredAt)
                .FirstOrDefault();

            next?.Confirm();
            return next;
        }

        public bool Validate()
        {
            return !string.IsNullOrWhiteSpace(ClubId)
                && !string.IsNullOrWhiteSpace(BookId)
                && !string.IsNullOrWhiteSpace(Title)
                && !string.IsNullOrWhiteSpace(Location)
                && MaxCapacity > 0
                && Deadline < DateTime;
        }

        public void Cancel()
        {
            Active = false;
        }
    }
}
