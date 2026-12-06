using KkOR.Data;
using KkOR.Model;
using KkOR.Session;
using System;
using System.Linq;

namespace KkOR.Service
{
    public class BookService
    {
        private readonly DataStorage data;
        private readonly AuthorizationService? auth;

        public BookService(DataStorage data, AuthorizationService? auth = null)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.auth = auth;
        }

        public Book[] GetAllBooks() => data.Books.Values.ToArray();
        public Book? GetBookDetails(string bookId) => data.GetBookById(bookId);

        public Book[] SearchBooks(string query)
        {
            query = query.Trim();
            return data.Books.Values.Where(book =>
                book.BookId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                book.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                book.Author.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                book.Isbn.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        public void AddBook(string title, string author, string isbn, int publishedYear,
            Category category)
        {
            auth?.RequireAdmin();

            ArgumentNullException.ThrowIfNull(category);
            Category storedCategory = data.GetCategoryById(category.CategoryId)
                ?? throw new InvalidOperationException($"A kategória nem található: {category.CategoryId}");

            if (!storedCategory.Active)
                throw new InvalidOperationException("Inaktív kategóriához nem vehető fel új könyv.");

            var book = new Book
            {
                BookId = ServiceIdGenerator.Next(data.Books, "B"),
                Active = true
            };
            book.UpdateDetails(title, author, isbn, publishedYear, storedCategory);

            data.Books[book.BookId] = book;
        }

        public void UpdateBook(string bookId, string title, string author, string isbn,
            int publishedYear, Category category)
        {
            auth?.RequireAdmin();

            if (string.IsNullOrWhiteSpace(bookId))
                throw new ArgumentException("A könyv azonosítója nem lehet üres.", nameof(bookId));
            ArgumentNullException.ThrowIfNull(category);

            Book book = data.GetBookById(bookId)
                ?? throw new InvalidOperationException($"A könyv nem található: {bookId}");

            Category storedCategory = data.GetCategoryById(category.CategoryId)
                ?? throw new InvalidOperationException($"A kategória nem található: {category.CategoryId}");

            if (!storedCategory.Active && !string.Equals(book.CategoryId, storedCategory.CategoryId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Inaktív kategóriára nem módosítható a könyv.");

            book.UpdateDetails(title, author, isbn, publishedYear, storedCategory);
        }

        public void DeactivateBook(string bookId)
        {
            auth?.RequireAdmin();

            if (string.IsNullOrWhiteSpace(bookId))
                throw new ArgumentException("A könyv azonosítója nem lehet üres.", nameof(bookId));

            Book book = data.GetBookById(bookId)
                ?? throw new InvalidOperationException($"A könyv nem található: {bookId}");

            if (!book.Active)
                throw new InvalidOperationException("A könyv már inaktív.");

            book.Deactivate();
        }
    }
}
