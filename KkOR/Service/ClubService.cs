using KkOR.Data;
using KkOR.Model;
using KkOR.Session;
using System;
using System.Collections.Generic;
using System.Linq;

namespace KkOR.Service
{
    public class ClubService
    {
        private readonly DataStorage data;
        private readonly AuthorizationService? auth;

        public ClubService(DataStorage data, AuthorizationService? auth = null)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.auth = auth;
        }

        public Club[] GetAllClubs() => data.Clubs.Values.ToArray();
        public Club[] GetActiveClubs() => data.Clubs.Values.Where(c => c.Active).ToArray();
        public Club? GetClubDetails(string clubId) => data.GetClubById(clubId);

        public Club[] SearchClubs(string query)
        {
            query = query.Trim();
            return data.Clubs.Values.Where(club =>
                club.ClubId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                club.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                club.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                club.CategoryId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                club.LeaderId.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        public void JoinClub(Member member, string clubId)
        {
            ArgumentNullException.ThrowIfNull(member);
            if (string.IsNullOrWhiteSpace(clubId))
                throw new ArgumentException("A klub azonosítója nem lehet üres.", nameof(clubId));

            if (auth is not null)
            {
                Member activeMember = auth.RequireMember();
                if (!string.Equals(activeMember.MemberId, member.MemberId, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Csak a bejelentkezett tag nevében lehet csatlakozni.");
            }

            Member storedMember = data.GetMemberById(member.MemberId)
                ?? throw new InvalidOperationException($"A tag nem található: {member.MemberId}");
            if (storedMember is ClubLeader)
                throw new UnauthorizedAccessException("Klubvezetőként nem lehet tagként csatlakozni.");

            Club club = data.GetClubById(clubId)
                ?? throw new InvalidOperationException($"A klub nem található: {clubId}");

            club.AddMember(storedMember);
        }

        public Club CreateClub(ClubLeader leader, string name, string description, Category category)
        {
            ArgumentNullException.ThrowIfNull(leader);
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A klub neve nem lehet üres.", nameof(name));
            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("A klub leírása nem lehet üres.", nameof(description));
            ArgumentNullException.ThrowIfNull(category);

            if (auth is not null)
            {
                ClubLeader activeLeader = auth.RequireLeader();
                if (!string.Equals(activeLeader.MemberId, leader.MemberId, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Csak a bejelentkezett klubvezető hozhat létre klubot.");
            }

            Member storedUser = data.GetMemberById(leader.MemberId)
                ?? throw new InvalidOperationException($"A klubvezető nem található: {leader.MemberId}");
            if (storedUser is not ClubLeader storedLeader)
                throw new UnauthorizedAccessException("Csak klubvezető jogosultságú felhasználó vezethet klubot.");

            Category storedCategory = data.GetCategoryById(category.CategoryId)
                ?? throw new InvalidOperationException($"A kategória nem található: {category.CategoryId}");
            if (!storedCategory.Active)
                throw new InvalidOperationException("Inaktív kategóriával nem hozható létre klub.");

            var club = new Club
            {
                ClubId = ServiceIdGenerator.Next(data.Clubs, "C"),
                Name = name.Trim(),
                Description = description.Trim(),
                CategoryId = storedCategory.CategoryId,
                LeaderId = storedLeader.MemberId,
                MemberIds = new List<string> { storedLeader.MemberId },
                Active = true
            };

            data.Clubs[club.ClubId] = club;
            return club;
        }

        public void DeactivateClub(ClubLeader leader, string clubId)
        {
            ArgumentNullException.ThrowIfNull(leader);
            if (string.IsNullOrWhiteSpace(clubId))
                throw new ArgumentException("A klub azonosítója nem lehet üres.", nameof(clubId));

            Club club = data.GetClubById(clubId)
                ?? throw new InvalidOperationException($"A klub nem található: {clubId}");

            if (auth is not null)
                auth.RequireLeaderOfClub(club);

            if (!string.Equals(club.LeaderId, leader.MemberId, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException($"Nincs vezetői jogosultságod a(z) '{club.Name}' ({club.ClubId}) klubhoz.");

            if (!club.Active)
                throw new InvalidOperationException("A klub már inaktív.");

            club.Deactivate();
        }
    }
}
