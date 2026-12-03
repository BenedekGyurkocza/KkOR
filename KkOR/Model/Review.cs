using System;
using System.Collections.Generic;
using System.Text;

namespace KkOR.Model
{
    public class Review
    {
        public string ReviewId { get; set; } = "";
        public string BookId { get; set; } = "";
        public string MemberId { get; set; } = "";
        public int Rating { get; set; }
        public string Comment { get; set; } = "";
        public DateTime Timestamp { get; set; }

        public bool ValidateRating() => throw new NotImplementedException();
        public void Update(int rating, string comment) => throw new NotImplementedException();
    }
}
