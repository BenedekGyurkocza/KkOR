using KkOR.Data;
using KkOR.Model;
using KkOR.Service;
using KkOR.Session;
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

        var services = new ServiceRegistry(data);

        /*
        // SessionManager TempTests, to be deleted
        var sessionManager = new SessionManager(data);

        // 1. Successful login
        try
        {
            var leaderSession = sessionManager.StartSession(UserRole.Leader, "M001");
            Console.WriteLine($"Leader teszt: {leaderSession.GetType().Name}");

            var memberSession = sessionManager.StartSession(UserRole.Member, "M002");
            Console.WriteLine($"Member teszt: {memberSession.GetType().Name}");

            var adminSession = sessionManager.StartSession(UserRole.Admin);
            Console.WriteLine($"Admin teszt: {adminSession.GetType().Name}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Session teszt hiba: {ex.Message}");
        }

        // 2. Error test - Invalid ID
        try
        {
            sessionManager.StartSession(UserRole.Member, "INVALID_ID");
            Console.WriteLine("Hibás ID teszt: FAILED");
        }
        catch (InvalidOperationException)
        {
            Console.WriteLine("Hibás ID teszt: PASSED");
        }

        // 3. Error test - Missing member ID for Member
        try
        {
            sessionManager.StartSession(UserRole.Member);
            Console.WriteLine("Hiányzó tag ID teszt: FAILED");
        }
        catch (ArgumentException)
        {
            Console.WriteLine("Hiányzó tag ID teszt: PASSED");
        }

        // 4. Error test - Missing member ID for Leader
        try
        {
            sessionManager.StartSession(UserRole.Leader);
            Console.WriteLine("Hiányzó vezető ID teszt: FAILED");
        }
        catch (ArgumentException)
        {
            Console.WriteLine("Hiányzó vezető ID teszt: PASSED");
        }

        // 5. Error test - Invalid role
        try
        {
            sessionManager.StartSession(UserRole.Leader, "M002");
            Console.WriteLine("Szerepkör teszt: FAILED");
        }
        catch (InvalidOperationException)
        {
            Console.WriteLine("Szerepkör teszt: PASSED");
        }

        // 6. End session
        sessionManager.EndSession();
        Console.WriteLine($"Session lezárva: {sessionManager.GetCurrentSession() == null}");

        Console.ReadKey();
        Console.Clear();

        // End SessionManager TempTests
        */

        //ennek majd kelleni fog egy nagyon súlyos refaktorálás
        while (true)
        {
            Console.WriteLine("Könyvklub és Olvasókör");
            Console.WriteLine($"Betöltve: {data.Books.Count} könyv, {data.Categories.Count} kategória, " +
                $"{data.Members.Count} tag, {data.Clubs.Count} klub, {data.Events.Count} esemény, " +
                $"{data.Registrations.Count} jelentkezés, {data.Reviews.Count} értékelés.");
            Console.WriteLine("\nMit szeretnél keresni?");
            Console.WriteLine("1 - Könyvek");
            Console.WriteLine("2 - Klubok");
            Console.WriteLine("3 - Események");
            Console.WriteLine("4 - Értékelések");
            Console.Write("Választás (0 = kilépés): ");

            string? category = Console.ReadLine()?.Trim();
            if (category is null or "0")
                break;

            Console.Write("Keresés (Enter = összes): ");
            string? query = Console.ReadLine();
            if (query == null)
                break;

            Console.Clear();
            switch (category)
            {
                case "1":
                    PrintBooks(string.IsNullOrWhiteSpace(query) ? services.Books.GetAllBooks() : services.Books.SearchBooks(query), data);
                    break;
                case "2":
                    PrintClubs(string.IsNullOrWhiteSpace(query) ? services.Clubs.GetAllClubs() : services.Clubs.SearchClubs(query), data);
                    break;
                case "3":
                    PrintEvents(string.IsNullOrWhiteSpace(query) ? services.Events.GetAllEvents() : services.Events.SearchEvents(query), data);
                    break;
                case "4":
                    PrintReviews(string.IsNullOrWhiteSpace(query) ? services.Reviews.GetAllReviews() : services.Reviews.SearchReviews(query), data);
                    break;
                default:
                    Console.WriteLine("Érvénytelen választás.");
                    break;
            }
            Console.WriteLine("\n");
        }
    }

    //ezeknek valsz kell külön osztály de még nem tudom hogyan
    private static void PrintBooks(Book[] books, DataStorage data)
    {
        if (books.Length == 0) { Console.WriteLine("Nincs találat."); return; }
        foreach (var book in books)
        {
            var category = data.GetCategoryById(book.CategoryId);
            Console.WriteLine($"[{book.BookId}] {book.Title} - {book.Author} ({book.PublishedYear})");
            Console.WriteLine($"  ISBN: {book.Isbn} | Kategória: {category?.Name ?? book.CategoryId} | {(book.Active ? "Aktív" : "Inaktív")}");
        }
    }

    private static void PrintClubs(Club[] clubs, DataStorage data)
    {
        if (clubs.Length == 0) { Console.WriteLine("Nincs találat."); return; }
        foreach (var club in clubs)
        {
            var category = data.GetCategoryById(club.CategoryId);
            Console.WriteLine($"[{club.ClubId}] {club.Name}");
            Console.WriteLine($"  {club.Description}");
            Console.WriteLine($"  Kategória: {category?.Name ?? club.CategoryId} | Vezető: {club.LeaderId} | Tagok: {club.MemberIds.Count} | {(club.Active ? "Aktív" : "Inaktív")}");
        }
    }

    private static void PrintEvents(Event[] events, DataStorage data)
    {
        if (events.Length == 0) { Console.WriteLine("Nincs találat."); return; }
        foreach (var item in events)
        {
            var club = data.GetClubById(item.ClubId);
            var book = data.GetBookById(item.BookId);
            Console.WriteLine($"[{item.EventId}] {item.Title} - {item.DateTime:g}");
            Console.WriteLine($"  Helyszín: {item.Location} | Klub: {club?.Name ?? item.ClubId}");
            Console.WriteLine($"  Könyv: {book?.Title ?? item.BookId} | Férőhely: {item.MaxCapacity} | Határidő: {item.Deadline:g} | {(item.Active ? "Aktív" : "Inaktív")}");
        }
    }

    private static void PrintReviews(Review[] reviews, DataStorage data)
    {
        if (reviews.Length == 0) { Console.WriteLine("Nincs találat."); return; }
        foreach (var review in reviews)
        {
            var book = data.GetBookById(review.BookId);
            Console.WriteLine($"[{review.ReviewId}] {book?.Title ?? review.BookId} - {review.Rating}/5 ({review.Timestamp:g})");
            Console.WriteLine($"  Tag: {review.MemberId} | {review.Comment}");
            
        }
    }
}
