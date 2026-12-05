using System;
using System.Collections.Generic;
using System.Linq;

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

        public void AddMember(Member member)
        {
            ArgumentNullException.ThrowIfNull(member);
            if (string.IsNullOrWhiteSpace(member.MemberId))
                throw new ArgumentException("A tag azonosítója nem lehet üres.", nameof(member));
            if (!Active)
                throw new InvalidOperationException("Inaktív klubhoz nem lehet csatlakozni.");
            if (MemberIds.Any(id => string.Equals(id, member.MemberId, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A tag már tagja ennek a klubnak.");

            MemberIds.Add(member.MemberId);
        }

        public void Deactivate()
        {
            Active = false;
        }
    }
}
