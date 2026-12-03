using KkOR.Data;
using KkOR.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace KkOR.Service
{
    public class BookService
    {
        private readonly DataStorage data;

        public BookService(DataStorage data)
        {
            this.data = data;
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
            Category category) => throw new NotImplementedException();
        public void UpdateBook(string bookId, string title, string author, string isbn,
            int publishedYear, Category category) => throw new NotImplementedException();
        public void DeactivateBook(string bookId) => throw new NotImplementedException();
    }
}
