using System;
using System.Collections.Generic;
using System.Text;

namespace KkOR.Model
{
    public class Club
    {
        public string ClubId { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string CategoryId { get; set; } = "";
        public string LeaderId { get; set; } = "";
        public List<string> MemberIds { get; set; } = new();
        public bool Active { get; set; }

        public void AddMember(Member member) => throw new NotImplementedException();
        public void Deactivate() => throw new NotImplementedException();
    }
}
