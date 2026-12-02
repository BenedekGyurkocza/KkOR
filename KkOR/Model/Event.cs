using System;
using System.Collections.Generic;
using System.Text;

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

        public bool HasAvailableCapacity() => throw new NotImplementedException();
        public void PromoteNextWaitlisted() => throw new NotImplementedException();
        public bool Validate() => throw new NotImplementedException();
        public void Cancel() => throw new NotImplementedException();
    }
}
