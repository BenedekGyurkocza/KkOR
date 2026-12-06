using System;

namespace KkOR.Model
{
    public class Registration
    {
        public string RegistrationId { get; set; } = "";
        public string EventId { get; set; } = "";
        public string MemberId { get; set; } = "";
        public DateTime RegisteredAt { get; set; }
        public RegistrationStatus Status { get; set; }

        public void Confirm()
        {
            Status = RegistrationStatus.Confirmed;
        }

        public void Waitlist()
        {
            Status = RegistrationStatus.Waitlisted;
        }

        public void Cancel()
        {
            Status = RegistrationStatus.Cancelled;
        }
    }
}
