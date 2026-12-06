using System;
using KkOR.Model;
using KkOR.Service;

namespace KkOR.Session
{
    public abstract class Session
    {
        public Book[] SearchBooks(ServiceRegistry services, string query = "")
        {
            ArgumentNullException.ThrowIfNull(services);

            // ha nincs keresőszó, visszaadjuk az összes könyvet; különben szűrünk találatra
            return string.IsNullOrWhiteSpace(query)
                ? services.Books.GetAllBooks()
                : services.Books.SearchBooks(query);
        }
    }
}
