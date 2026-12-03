using KkOR.Data;
using KkOR.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KkOR.Service
{
    public class ClubService
    {
        private readonly DataStorage data;

        public ClubService(DataStorage data)
        {
            this.data = data;
        }

        public Club[] GetAllClubs() => data.Clubs.Values.ToArray();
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

        public void AddClub(string name, string description, string categoryId,
            string leaderId) => throw new NotImplementedException();
        public void UpdateClub(string clubId, string name, string description,
            string categoryId, string leaderId) => throw new NotImplementedException();
        public void DeactivateClub(string clubId) => throw new NotImplementedException();
    }
}
