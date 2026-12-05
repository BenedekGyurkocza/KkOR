using KkOR.Data;
using KkOR.Model;
using KkOR.Session;
using System;
using System.Linq;

namespace KkOR.Service
{
    public class ReviewService
    {
        private readonly DataStorage data;
        private readonly AuthorizationService? auth;

        public ReviewService(DataStorage data, AuthorizationService? auth = null)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.auth = auth;
        }

        public Review[] GetAllReviews() => data.Reviews.Values.ToArray();

        public Review[] SearchReviews(string query)
        {
            query = query.Trim();
            return data.Reviews.Values.Where(review =>
                review.ReviewId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                review.BookId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                review.MemberId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                review.Comment.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                review.Rating.ToString().Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        public Review CreateReview(Member member, string bookId, int rating, string comment)
        {
            ArgumentNullException.ThrowIfNull(member);
            if (string.IsNullOrWhiteSpace(bookId))
                throw new ArgumentException("A könyv azonosítója nem lehet üres.", nameof(bookId));
            ArgumentNullException.ThrowIfNull(comment);

            if (auth is not null)
            {
                Member activeMember = auth.RequireMember();
                if (!string.Equals(activeMember.MemberId, member.MemberId, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Csak a bejelentkezett tag írhat értékelést.");
            }

            Member storedMember = data.GetMemberById(member.MemberId)
                ?? throw new InvalidOperationException($"A tag nem található: {member.MemberId}");
            if (storedMember is ClubLeader)
                throw new UnauthorizedAccessException("Klubvezetőként nem lehet könyvet értékelni.");

            Book book = data.GetBookById(bookId)
                ?? throw new InvalidOperationException($"A könyv nem található: {bookId}");

            if (rating < 1 || rating > 10)
                throw new ArgumentOutOfRangeException(nameof(rating), "Az értékelésnek 1 és 10 között kell lennie.");

            bool alreadyReviewed = data.Reviews.Values.Any(r =>
                string.Equals(r.BookId, book.BookId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(r.MemberId, storedMember.MemberId, StringComparison.OrdinalIgnoreCase));

            if (alreadyReviewed)
                throw new InvalidOperationException("Egy tag egy könyvet csak egyszer értékelhet.");

            var review = new Review
            {
                ReviewId = ServiceIdGenerator.Next(data.Reviews, "REV"),
                BookId = book.BookId,
                MemberId = storedMember.MemberId,
                Rating = rating,
                Comment = comment.Trim()
            };

            data.Reviews[review.ReviewId] = review;
            return review;
        }

        public void UpdateReview(Member member, string reviewId, int rating, string comment)
        {
            ArgumentNullException.ThrowIfNull(member);
            if (string.IsNullOrWhiteSpace(reviewId))
                throw new ArgumentException("Az értékelés azonosítója nem lehet üres.", nameof(reviewId));

            if (auth is not null)
            {
                Member activeMember = auth.RequireMember();
                if (!string.Equals(activeMember.MemberId, member.MemberId, StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException("Csak a bejelentkezett tag módosíthatja az értékelését.");
            }

            Review review = data.GetReviewById(reviewId)
                ?? throw new InvalidOperationException($"Az értékelés nem található: {reviewId}");

            if (!string.Equals(review.MemberId, member.MemberId, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Csak a saját értékelésedet módosíthatod.");

            review.Update(rating, comment);
        }
    }
}
