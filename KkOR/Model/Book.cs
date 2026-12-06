using System;
using System.Collections.Generic;

namespace KkOR.Model
{
    public class Book
    {
        private readonly List<Review> _reviews = new();

        public string BookId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Author { get; set; } = "";
        public string Isbn { get; set; } = "";
        public int PublishedYear { get; set; }
        public string CategoryId { get; set; } = "";
        public bool Active { get; set; }

        public Review[] GetReviews() => _reviews.ToArray();

        public bool Validate()
        {
            return !string.IsNullOrWhiteSpace(Title)
                && !string.IsNullOrWhiteSpace(Author)
                && !string.IsNullOrWhiteSpace(Isbn)
                && PublishedYear > 0
                && !string.IsNullOrWhiteSpace(CategoryId);
        }

        public void UpdateDetails(string title, string author, string isbn,
            int publishedYear, Category category)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("A könyv címe nem lehet üres.", nameof(title));
            if (string.IsNullOrWhiteSpace(author))
                throw new ArgumentException("A szerző nem lehet üres.", nameof(author));
            if (string.IsNullOrWhiteSpace(isbn))
                throw new ArgumentException("Az ISBN nem lehet üres.", nameof(isbn));
            if (publishedYear <= 0)
                throw new ArgumentOutOfRangeException(nameof(publishedYear), "A kiadási évnek pozitív számnak kell lennie.");
            ArgumentNullException.ThrowIfNull(category);
            if (string.IsNullOrWhiteSpace(category.CategoryId))
                throw new ArgumentException("A kategória azonosítója nem lehet üres.", nameof(category));

            Title = title.Trim();
            Author = author.Trim();
            Isbn = isbn.Trim();
            PublishedYear = publishedYear;
            CategoryId = category.CategoryId;
        }

        public void Deactivate()
        {
            Active = false;
        }
    }
}
