using System;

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

        public bool ValidateRating() => Rating >= 1 && Rating <= 10;

        public void Update(int rating, string comment)
        {
            if (rating < 1 || rating > 10)
                throw new ArgumentOutOfRangeException(nameof(rating), "Az értékelésnek 1 és 10 között kell lennie.");
            ArgumentNullException.ThrowIfNull(comment);

            Rating = rating;
            Comment = comment.Trim();
        }
    }
}
