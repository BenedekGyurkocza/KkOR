using System;
using System.Linq;
using KkOR.Data;
using KkOR.Model;
using KkOR.Service;

namespace KkOR.Session
{
    public class AdminSession : Session
    {
        public Book[] GetActiveBooks(ServiceRegistry services)
        {
            ArgumentNullException.ThrowIfNull(services);

            // kikeressük a könyveket és kiszedjük az inaktívakat
            return services.Books.GetAllBooks()
                .Where(b => b.Active)
                .ToArray();
        }

        public void AddBook(ServiceRegistry services, DataStorage data, string title, string author, string isbn,
            int publishedYear, string categoryId)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(data);

            // megkeressük a kategóriát és felvesszük az új könyvet
            Category category = data.GetCategoryById(categoryId)
                ?? throw new InvalidOperationException($"A kategória nem található: {categoryId}");

            services.Books.AddBook(title, author, isbn, publishedYear, category);
        }

        public void UpdateBook(ServiceRegistry services, DataStorage data, string bookId, string title, string author,
            string isbn, int publishedYear, string categoryId)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(data);

            // megkeressük a kategóriát és frissítjük a könyv adatait
            Category category = data.GetCategoryById(categoryId)
                ?? throw new InvalidOperationException($"A kategória nem található: {categoryId}");

            services.Books.UpdateBook(bookId, title, author, isbn, publishedYear, category);
        }

        public void DeactivateBook(ServiceRegistry services, string bookId)
        {
            ArgumentNullException.ThrowIfNull(services);

            // inaktiváljuk a kiválasztott könyvet (törlés nélkül)
            services.Books.DeactivateBook(bookId);
        }

        public Statistics GenerateStatistics(ServiceRegistry services, DateTime startDate, DateTime endDate)
        {
            ArgumentNullException.ThrowIfNull(services);

            // lekérjük a megadott időszakra vonatkozó statisztikákat
            return services.Statistics.GenerateStatistics(startDate, endDate);
        }
    }
}
