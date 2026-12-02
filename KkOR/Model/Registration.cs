using System;
using System.Collections.Generic;
using System.Text;

namespace KkOR.Model
{
    public class Registration
    {
        public string RegistrationId { get; set; } = "";
        public string EventId { get; set; } = "";
        public string MemberId { get; set; } = "";
        public DateTime RegisteredAt { get; set; }
        public RegistrationStatus Status { get; set; }

        public void Confirm() => throw new NotImplementedException();
        public void Waitlist() => throw new NotImplementedException();
        public void Cancel() => throw new NotImplementedException();
    }
}
