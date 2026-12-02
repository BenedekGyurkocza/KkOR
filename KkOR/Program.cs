using KkOR.Data;
using KkOR.Model;
using KkOR.Service;
using System.Text;
using System.Text.Json;

namespace KkOR;

internal class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        // ide kell majd egy rendes elérési útvonal implementáció, most a kód könyvtárában keresi a JSON fájlt
        string filePath = args.Length > 0 ? args[0] :
            Path.Combine(AppContext.BaseDirectory, "konyvklub.json");

        DataStorage data;
        try
        {
            data = new DataLoader().Load(filePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or JsonException or ArgumentException or NullReferenceException)
        {
            Console.Error.WriteLine($"Adatbetöltési hiba: {ex.Message}");
            Environment.ExitCode = 1;
            return;
        }

        Console.WriteLine("Könyvklub - Proof of Concept");
        Console.WriteLine($"Betöltve: {data.Books.Count} könyv, {data.Categories.Count} kategória, " +
            $"{data.Members.Count} tag, {data.Clubs.Count} klub, {data.Events.Count} esemény, " +
            $"{data.Registrations.Count} jelentkezés, {data.Reviews.Count} értékelés.");

        var bookServices = new BookService(data);
        while (true)
        {
            Console.Write("\nKeresés (cím, szerző, ID, ISBN; Enter = összes, 0 = kilépés): ");
            string? query = Console.ReadLine();
            if (query == null || query.Trim() == "0")
                break;

            var books = string.IsNullOrWhiteSpace(query)
                ? bookServices.GetAllBooks()
                : bookServices.SearchBooks(query);

            if (books.Length == 0)
                Console.WriteLine("Nincs találat.");

            foreach (var book in books)
            {
                var category = data.GetCategoryById(book.CategoryId);
                Console.WriteLine($"[{book.BookId}] {book.Title} - {book.Author} ({book.PublishedYear})");
                Console.WriteLine($"  ISBN: {book.Isbn} | Kategória: {category?.Name ?? book.CategoryId} | " +
                    $"{(book.Active ? "Aktív" : "Inaktív")}");
            }
        }
    }
}
