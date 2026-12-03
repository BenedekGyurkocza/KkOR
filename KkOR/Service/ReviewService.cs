using KkOR.Data;
using KkOR.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KkOR.Service
{
    public class ReviewService
    {
        private readonly DataStorage data;

        public ReviewService(DataStorage data)
        {
            this.data = data;
        }

        public Review[] GetAllReviews() => data.Reviews.Values.ToArray();
        public Review? GetReviewDetails(string reviewId) => data.GetReviewById(reviewId);

        public Review[] GetReviewsForBook(string bookId) => data.Reviews.Values
            .Where(review => review.BookId.Equals(bookId, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        public Review[] GetReviewsByMember(string memberId) => data.Reviews.Values
            .Where(review => review.MemberId.Equals(memberId, StringComparison.OrdinalIgnoreCase))
            .ToArray();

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

        public void AddReview(string bookId, string memberId, int rating, string comment,
            DateTime timestamp) => throw new NotImplementedException();
        public void UpdateReview(string reviewId, int rating, string comment) =>
            throw new NotImplementedException();
    }
}
