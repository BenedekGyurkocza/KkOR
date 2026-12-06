using KkOR.Data;
using KkOR.Model;
using KkOR.Session;
using System;
using System.Linq;

namespace KkOR.Service
{
    public class RegistrationService
    {
        private readonly DataStorage data;
        private readonly AuthorizationService? auth;

        public RegistrationService(DataStorage data, AuthorizationService? auth = null)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.auth = auth;
        }

        public Registration Register(Member member, string eventId)
        {
            ArgumentNullException.ThrowIfNull(member);
            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Az esemény azonosítója nem lehet üres.", nameof(eventId));

            if (auth is not null)
            {
                Member activeMember = auth.RequireMember();
                if (!string.Equals(activeMember.MemberId, member.MemberId, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Csak a bejelentkezett tag jelentkezhet.");
            }

            Member storedMember = data.GetMemberById(member.MemberId)
                ?? throw new InvalidOperationException($"A tag nem található: {member.MemberId}");
            if (storedMember is ClubLeader)
                throw new UnauthorizedAccessException("Klubvezetőként nem lehet eseményre jelentkezni.");

            Event ev = data.GetEventById(eventId)
                ?? throw new InvalidOperationException($"Az esemény nem található: {eventId}");
            Club club = data.GetClubById(ev.ClubId)
                ?? throw new InvalidOperationException($"Az eseményhez tartozó klub nem található: {ev.ClubId}");

            bool isClubMember = club.MemberIds.Any(id =>
                string.Equals(id, storedMember.MemberId, StringComparison.OrdinalIgnoreCase));
            if (!isClubMember)
                throw new UnauthorizedAccessException("Csak a klub tagjai jelentkezhetnek az eseményre.");

            if (!ev.Active)
                throw new InvalidOperationException("Lemondott eseményre nem lehet jelentkezni.");

            DateTime currentTime = DateTime.Now;
            if (ev.DateTime <= currentTime)
                throw new InvalidOperationException("Már elkezdődött vagy múltbeli eseményre nem lehet jelentkezni.");
            if (ev.Deadline < currentTime)
                throw new InvalidOperationException("Az esemény jelentkezési határideje lejárt.");

            bool alreadyRegistered = data.Registrations.Values.Any(r =>
                string.Equals(r.EventId, ev.EventId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(r.MemberId, storedMember.MemberId, StringComparison.OrdinalIgnoreCase));
            if (alreadyRegistered)
                throw new InvalidOperationException("Egy tag egy eseményre legfeljebb egyszer jelentkezhet.");

            int confirmedCount = data.Registrations.Values.Count(r =>
                string.Equals(r.EventId, ev.EventId, StringComparison.OrdinalIgnoreCase) &&
                r.Status == RegistrationStatus.Confirmed);

            var registration = new Registration
            {
                RegistrationId = ServiceIdGenerator.Next(data.Registrations, "REG"),
                EventId = ev.EventId,
                MemberId = storedMember.MemberId,
                RegisteredAt = currentTime
            };

            if (ev.HasAvailableCapacity(confirmedCount))
                registration.Confirm();
            else
                registration.Waitlist();

            data.Registrations[registration.RegistrationId] = registration;
            return registration;
        }

        public void CancelRegistration(Member member, string registrationId)
        {
            ArgumentNullException.ThrowIfNull(member);
            if (string.IsNullOrWhiteSpace(registrationId))
                throw new ArgumentException("A jelentkezés azonosítója nem lehet üres.", nameof(registrationId));

            if (auth is not null)
            {
                Member activeMember = auth.RequireMember();
                if (!string.Equals(activeMember.MemberId, member.MemberId, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Csak a bejelentkezett tag mondhatja le a jelentkezést.");
            }

            Registration registration = data.GetRegistrationById(registrationId)
                ?? throw new InvalidOperationException($"A jelentkezés nem található: {registrationId}");

            if (!string.Equals(registration.MemberId, member.MemberId, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Csak a saját jelentkezésedet mondhatod le.");

            if (registration.Status == RegistrationStatus.Cancelled)
                throw new InvalidOperationException("A jelentkezés már le van mondva.");

            Event ev = data.GetEventById(registration.EventId)
                ?? throw new InvalidOperationException($"Az esemény nem található: {registration.EventId}");

            if (DateTime.Now > ev.Deadline)
                throw new InvalidOperationException("A jelentkezési határidő lejárt, a jelentkezés már nem mondható le.");

            bool wasConfirmed = registration.Status == RegistrationStatus.Confirmed;
            registration.Cancel();

            if (wasConfirmed && ev.Active)
            {
                ev.PromoteNextWaitlisted(data.Registrations.Values);
            }
        }
    }
}
