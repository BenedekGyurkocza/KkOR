using System;
using System.Globalization;
using System.IO;
using System.Linq;
using KkOR.Data;
using KkOR.Model;
using KkOR.Service;
using KkOR.Session;

namespace KkOR.UI;

public class ConsoleUI
{
    private readonly DataStorage _data;
    private readonly ServiceRegistry _services;
    private readonly SessionManager _sessionManager;
    private readonly AuthorizationService _auth;

    internal bool ExitRequested { get; private set; }

    public ConsoleUI(
        DataStorage data,
        ServiceRegistry services,
        SessionManager sessionManager,
        AuthorizationService auth)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
    }

    public void ShowMainMenu(UserRole role)
    {
        ExitRequested = false;

        switch (role)
        {
            case UserRole.Member:
                ShowMemberMenu();
                break;
            case UserRole.Leader:
                ShowLeaderMenu();
                break;
            case UserRole.Admin:
                ShowAdminMenu();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(role));
        }
    }

    public void ShowMemberMenu()
    {
        Member member = _auth.RequireMember();

        while (_sessionManager.GetCurrentSession() is MemberSession session && !ExitRequested)
        {
            ShowMessage($"=== Tag: {member.Name} ({member.MemberId}) ===");
            ShowMessage("1 - Aktív klubok böngészése");
            ShowMessage("2 - Csatlakozás aktív klubhoz");
            ShowMessage("3 - Elérhető események keresése");
            ShowMessage("4 - Jelentkezés eseményre");
            ShowMessage("5 - Saját jelentkezés lemondása");
            ShowMessage("6 - Könyvek és értékelések böngészése");
            ShowMessage("7 - Könyv értékelése");
            ShowMessage("8 - Saját értékelés módosítása");
            ShowMessage("V - Szerepkör / felhasználó váltása");
            ShowMessage("0 - Kilépés");
            Console.Write("Választás: ");

            string choice = ReadMenuChoice();
            if (choice == "0")
            {
                ExitRequested = true;
                return;
            }
            if (string.Equals(choice, "V", StringComparison.OrdinalIgnoreCase))
            {
                _sessionManager.EndSession();
                SafeClear();
                return;
            }

            SafeClear();
            ExecuteSafely(() =>
            {
                _auth.RequireMember();
                switch (choice)
                {
                    case "1":
                        BrowseActiveClubs(session);
                        break;
                    case "2":
                        JoinClub(session);
                        break;
                    case "3":
                        SearchAvailableEvents(session);
                        break;
                    case "4":
                        RegisterForEvent(session);
                        break;
                    case "5":
                        CancelOwnRegistration(session);
                        break;
                    case "6":
                        BrowseBooks(session);
                        break;
                    case "7":
                        CreateReview(session);
                        break;
                    case "8":
                        UpdateOwnReview(session);
                        break;
                    default:
                        ShowMessage("Érvénytelen választás.");
                        break;
                }
            });
            ShowMessage("");
        }
    }

    public void ShowLeaderMenu()
    {
        ClubLeader leader = _auth.RequireLeader();

        while (_sessionManager.GetCurrentSession() is LeaderSession session && !ExitRequested)
        {
            ShowMessage($"=== Klubvezető: {leader.Name} ({leader.MemberId}) ===");
            ShowMessage("1 - Saját klubok és események megtekintése");
            ShowMessage("2 - Könyvek és értékelések böngészése");
            ShowMessage("3 - Új könyvklub létrehozása");
            ShowMessage("4 - Saját klub inaktiválása");
            ShowMessage("5 - Új esemény létrehozása");
            ShowMessage("6 - Saját klub eseményének lemondása");
            ShowMessage("V - Szerepkör / felhasználó váltása");
            ShowMessage("0 - Kilépés");
            Console.Write("Választás: ");

            string choice = ReadMenuChoice();
            if (choice == "0")
            {
                ExitRequested = true;
                return;
            }
            if (string.Equals(choice, "V", StringComparison.OrdinalIgnoreCase))
            {
                _sessionManager.EndSession();
                SafeClear();
                return;
            }

            SafeClear();
            ExecuteSafely(() =>
            {
                _auth.RequireLeader();
                switch (choice)
                {
                    case "1":
                        BrowseOwnClubs(session);
                        break;
                    case "2":
                        BrowseBooks(session);
                        break;
                    case "3":
                        CreateClub(session);
                        break;
                    case "4":
                        DeactivateOwnClub(session);
                        break;
                    case "5":
                        CreateEvent(session);
                        break;
                    case "6":
                        CancelOwnClubEvent(session);
                        break;
                    default:
                        ShowMessage("Érvénytelen választás.");
                        break;
                }
            });
            ShowMessage("");
        }
    }

    public void ShowAdminMenu()
    {
        _auth.RequireAdmin();

        while (_sessionManager.GetCurrentSession() is AdminSession session && !ExitRequested)
        {
            ShowMessage("=== Adminisztrátor ===");
            ShowMessage("1 - Könyvek és értékelések böngészése");
            ShowMessage("2 - Új könyv felvétele");
            ShowMessage("3 - Könyv adatainak módosítása");
            ShowMessage("4 - Könyv inaktiválása");
            ShowMessage("5 - Időszakos statisztikák lekérdezése");
            ShowMessage("V - Szerepkör / felhasználó váltása");
            ShowMessage("0 - Kilépés");
            Console.Write("Választás: ");

            string choice = ReadMenuChoice();
            if (choice == "0")
            {
                ExitRequested = true;
                return;
            }
            if (string.Equals(choice, "V", StringComparison.OrdinalIgnoreCase))
            {
                _sessionManager.EndSession();
                SafeClear();
                return;
            }

            SafeClear();
            ExecuteSafely(() =>
            {
                _auth.RequireAdmin();
                switch (choice)
                {
                    case "1":
                        BrowseBooks(session);
                        break;
                    case "2":
                        AddBook(session);
                        break;
                    case "3":
                        UpdateBook(session);
                        break;
                    case "4":
                        DeactivateBook(session);
                        break;
                    case "5":
                        ViewStatistics(session);
                        break;
                    default:
                        ShowMessage("Érvénytelen választás.");
                        break;
                }
            });
            ShowMessage("");
        }
    }

    private string ReadInput()
    {
        string? raw = Console.ReadLine();
        if (raw is null)
            throw new EndOfStreamException("A bemenet véget ért.");

        return raw.Trim();
    }

    private void ShowMessage(string message)
    {
        Console.WriteLine(message);
    }

    private string ReadMenuChoice()
    {
        try
        {
            return ReadInput();
        }
        catch (EndOfStreamException)
        {
            return "0";
        }
    }

    private void ExecuteSafely(Action action)
    {
        try
        {
            action();
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowMessage($"Jogosultsági hiba: {ex.Message}");
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or EndOfStreamException)
        {
            ShowMessage($"Hiba: {ex.Message}");
        }
    }

    private void BrowseBooks(Session.Session session)
    {
        Console.Write("Keresés könyvre (Enter = összes): ");
        string query = ReadInput();
        Book[] books = session.SearchBooks(_services, query);

        if (books.Length == 0)
        {
            ShowMessage("Nincs találat.");
            return;
        }

        Review[] allReviews = _services.Reviews.GetAllReviews();
        foreach (Book book in books)
        {
            Category? category = _data.GetCategoryById(book.CategoryId);
            ShowMessage($"[{book.BookId}] {book.Title} - {book.Author} ({book.PublishedYear})");
            ShowMessage($"  ISBN: {book.Isbn} | Kategória: {category?.Name ?? book.CategoryId} | {(book.Active ? "Aktív" : "Inaktív")}");

            foreach (Review review in allReviews.Where(r => string.Equals(r.BookId, book.BookId, StringComparison.OrdinalIgnoreCase)))
            {
                ShowMessage($"    Értékelés [{review.ReviewId}] ({review.MemberId}): {review.Rating}/10 - {review.Comment}");
            }
        }
    }

    private void BrowseActiveClubs(MemberSession session)
    {
        Console.Write("Keresés aktív klubra (Enter = összes): ");
        string query = ReadInput();
        PrintClubs(session.GetActiveClubs(_services, query));
    }

    private void JoinClub(MemberSession session)
    {
        Club[] activeClubs = session.GetActiveClubs(_services);
        PrintClubs(activeClubs);
        if (activeClubs.Length == 0)
            return;

        string clubId = ReadRequiredText("Csatlakozni kívánt klub azonosítója: ");
        session.JoinClub(_services, clubId);
        ShowMessage($"Sikeresen csatlakoztál a(z) {clubId} klubhoz.");
    }

    private void SearchAvailableEvents(MemberSession session)
    {
        Console.Write("Szűrés eseményre (Enter = összes elérhető): ");
        string query = ReadInput();
        PrintEvents(session.SearchAvailableEvents(_services, query));
    }

    private void RegisterForEvent(MemberSession session)
    {
        Event[] available = session.SearchAvailableEvents(_services);
        PrintEvents(available);
        if (available.Length == 0)
            return;

        string eventId = ReadRequiredText("Esemény azonosítója: ");
        Registration registration = session.RegisterForEvent(_services, eventId);
        ShowMessage($"Sikeres jelentkezés [{registration.RegistrationId}] - Státusz: {registration.Status}");
    }

    private void CancelOwnRegistration(MemberSession session)
    {
        Registration[] ownRegistrations = session.GetActiveOwnRegistrations(_data);
        if (ownRegistrations.Length == 0)
        {
            ShowMessage("Nincs aktív saját jelentkezésed.");
            return;
        }

        foreach (Registration reg in ownRegistrations)
        {
            Event? ev = _services.Events.GetEventDetails(reg.EventId);
            ShowMessage($"[{reg.RegistrationId}] Esemény: {ev?.Title ?? reg.EventId} ({reg.EventId}) | Státusz: {reg.Status}");
        }

        string registrationId = ReadRequiredText("Lemondandó jelentkezés azonosítója: ");
        session.CancelRegistration(_services, registrationId);
        ShowMessage("A jelentkezés sikeresen lemondva.");
    }

    private void CreateReview(MemberSession session)
    {
        Book[] books = session.SearchBooks(_services);
        if (books.Length == 0)
        {
            ShowMessage("Nincs értékelhető könyv.");
            return;
        }

        foreach (Book book in books)
        {
            ShowMessage($"[{book.BookId}] {book.Title} - {book.Author}");
        }

        string bookId = ReadRequiredText("Könyv azonosítója: ");
        int rating = ReadInt("Értékelés (1-10): ");
        string comment = ReadRequiredText("Szöveges vélemény: ");

        Review review = session.CreateReview(_services, bookId, rating, comment);
        ShowMessage($"Értékelés mentve [{review.ReviewId}]: {review.Rating}/10");
    }

    private void UpdateOwnReview(MemberSession session)
    {
        Review[] ownReviews = session.GetOwnReviews(_services);
        if (ownReviews.Length == 0)
        {
            ShowMessage("Nincs saját értékelésed.");
            return;
        }

        foreach (Review review in ownReviews)
        {
            Book? book = _services.Books.GetBookDetails(review.BookId);
            ShowMessage($"[{review.ReviewId}] {book?.Title ?? review.BookId} - {review.Rating}/10: {review.Comment}");
        }

        string reviewId = ReadRequiredText("Módosítandó értékelés azonosítója: ");
        int rating = ReadInt("Új értékelés (1-10): ");
        string comment = ReadRequiredText("Új szöveges vélemény: ");

        session.UpdateReview(_services, reviewId, rating, comment);
        ShowMessage("Az értékelés sikeresen frissítve.");
    }

    private void BrowseOwnClubs(LeaderSession session)
    {
        PrintClubs(session.GetOwnClubs(_services));

        Event[] ownEvents = session.GetOwnClubEvents(_services);
        if (ownEvents.Length > 0)
        {
            ShowMessage("\nSaját klubok eseményei:");
            PrintEvents(ownEvents);
        }
    }

    private void CreateClub(LeaderSession session)
    {
        PrintActiveCategories();
        string name = ReadRequiredText("Klub neve: ");
        string description = ReadRequiredText("Klub leírása: ");
        string categoryId = ReadRequiredText("Fő kategória azonosítója: ");

        Club club = session.CreateClub(_services, _data, name, description, categoryId);
        ShowMessage($"Klub létrehozva: [{club.ClubId}] {club.Name}");
    }

    private void DeactivateOwnClub(LeaderSession session)
    {
        Club[] ownActiveClubs = session.GetOwnActiveClubs(_services);
        PrintClubs(ownActiveClubs);
        if (ownActiveClubs.Length == 0)
            return;

        string clubId = ReadRequiredText("Inaktiválandó klub azonosítója: ");
        session.DeactivateClub(_services, clubId);
        ShowMessage($"A(z) {clubId} klub inaktiválva.");
    }

    private void CreateEvent(LeaderSession session)
    {
        Club[] ownActiveClubs = session.GetOwnActiveClubs(_services);
        if (ownActiveClubs.Length == 0)
        {
            ShowMessage("Nincs aktív saját klubod esemény létrehozásához.");
            return;
        }

        ShowMessage("Saját aktív klubok:");
        PrintClubs(ownActiveClubs);
        ShowMessage("\nAktív könyvek:");
        foreach (Book book in session.GetActiveBooks(_services))
        {
            ShowMessage($"[{book.BookId}] {book.Title} - {book.Author}");
        }

        string clubId = ReadRequiredText("\nKlub azonosítója: ");
        string bookId = ReadRequiredText("Könyv azonosítója: ");
        string title = ReadRequiredText("Esemény megnevezése: ");
        DateTime dateTime = ReadDateTime("Esemény időpontja (pl. 2026-12-20 18:00): ");
        string location = ReadRequiredText("Helyszín vagy online link: ");
        int maxCapacity = ReadInt("Maximális létszám: ");
        DateTime deadline = ReadDateTime("Jelentkezési határidő (pl. 2026-12-19 23:59): ");

        Event created = session.CreateEvent(_services, clubId, bookId, title, dateTime, location, maxCapacity, deadline);
        ShowMessage($"Esemény létrehozva: [{created.EventId}] {created.Title}");
    }

    private void CancelOwnClubEvent(LeaderSession session)
    {
        Event[] activeEvents = session.GetOwnClubEvents(_services, activeOnly: true);
        PrintEvents(activeEvents);
        if (activeEvents.Length == 0)
            return;

        string eventId = ReadRequiredText("Lemondandó esemény azonosítója: ");
        session.CancelEvent(_services, eventId);
        ShowMessage($"A(z) {eventId} esemény lemondva.");
    }

    private void AddBook(AdminSession session)
    {
        PrintActiveCategories();
        string title = ReadRequiredText("Könyv címe: ");
        string author = ReadRequiredText("Szerző: ");
        string isbn = ReadRequiredText("ISBN: ");
        int publishedYear = ReadInt("Kiadási év: ");
        string categoryId = ReadRequiredText("Kategória azonosítója: ");

        session.AddBook(_services, _data, title, author, isbn, publishedYear, categoryId);
        ShowMessage("Új könyv sikeresen felvéve.");
    }

    private void UpdateBook(AdminSession session)
    {
        Book[] books = session.SearchBooks(_services);
        if (books.Length == 0)
        {
            ShowMessage("Nincs módosítható könyv.");
            return;
        }
        foreach (Book book in books)
        {
            ShowMessage($"[{book.BookId}] {book.Title} - {book.Author} ({book.PublishedYear})");
        }

        PrintActiveCategories();
        string bookId = ReadRequiredText("Módosítandó könyv azonosítója: ");
        string title = ReadRequiredText("Új cím: ");
        string author = ReadRequiredText("Új szerző: ");
        string isbn = ReadRequiredText("Új ISBN: ");
        int publishedYear = ReadInt("Új kiadási év: ");
        string categoryId = ReadRequiredText("Új kategória azonosítója: ");

        session.UpdateBook(_services, _data, bookId, title, author, isbn, publishedYear, categoryId);
        ShowMessage("A könyv adatai frissítve.");
    }

    private void DeactivateBook(AdminSession session)
    {
        Book[] activeBooks = session.GetActiveBooks(_services);
        if (activeBooks.Length == 0)
        {
            ShowMessage("Nincs aktív könyv.");
            return;
        }
        foreach (Book book in activeBooks)
        {
            ShowMessage($"[{book.BookId}] {book.Title} - {book.Author}");
        }

        string bookId = ReadRequiredText("Inaktiválandó könyv azonosítója: ");
        session.DeactivateBook(_services, bookId);
        ShowMessage($"A(z) {bookId} könyv inaktiválva.");
    }

    private void ViewStatistics(AdminSession session)
    {
        DateTime startDate = ReadDateTime("Kezdő dátum (pl. 2026-01-01): ");
        DateTime endDate = ReadDateTime("Záró dátum (pl. 2026-12-31): ");

        Statistics stats = session.GenerateStatistics(_services, startDate, endDate);

        ShowMessage($"\n=== Statisztikák ({stats.StartDate:d} - {stats.EndDate:d}) ===");
        ShowMessage("Legaktívabb klubok:");
        if (stats.ClubActivities.Length == 0)
        {
            ShowMessage("  Nincs adat a megadott időszakban.");
        }
        else
        {
            foreach (var item in stats.ClubActivities)
            {
                ShowMessage($"  [{item.Club.ClubId}] {item.Club.Name}: {item.ConfirmedRegistrationsCount} elfogadott jelentkezés");
            }
        }

        ShowMessage("\nLegjobbra értékelt könyvek (Top 5):");
        if (stats.TopRatedBooks.Length == 0)
        {
            ShowMessage("  Nincs adat a megadott időszakban.");
        }
        else
        {
            foreach (var item in stats.TopRatedBooks)
            {
                ShowMessage($"  [{item.Book.BookId}] {item.Book.Title}: {item.AverageRating:F2}/10 ({item.ReviewCount} értékelés)");
            }
        }
    }

    private void PrintActiveCategories()
    {
        ShowMessage("Elérhető kategóriák:");
        foreach (Category cat in _data.Categories.Values.Where(c => c.Active))
        {
            ShowMessage($"  [{cat.CategoryId}] {cat.Name}");
        }
    }

    private void PrintClubs(Club[] clubs)
    {
        if (clubs.Length == 0)
        {
            ShowMessage("Nincs találat.");
            return;
        }

        foreach (Club club in clubs)
        {
            Category? category = _data.GetCategoryById(club.CategoryId);
            ShowMessage($"[{club.ClubId}] {club.Name}");
            ShowMessage($"  {club.Description}");
            ShowMessage($"  Kategória: {category?.Name ?? club.CategoryId} | Vezető: {club.LeaderId} | Tagok: {club.MemberIds.Count} | {(club.Active ? "Aktív" : "Inaktív")}");
        }
    }

    private void PrintEvents(Event[] events)
    {
        if (events.Length == 0)
        {
            ShowMessage("Nincs találat.");
            return;
        }

        foreach (Event item in events)
        {
            Club? club = _services.Clubs.GetClubDetails(item.ClubId);
            Book? book = _services.Books.GetBookDetails(item.BookId);
            ShowMessage($"[{item.EventId}] {item.Title} - {item.DateTime:g}");
            ShowMessage($"  Helyszín: {item.Location} | Klub: {club?.Name ?? item.ClubId}");
            ShowMessage($"  Könyv: {book?.Title ?? item.BookId} | Férőhely: {item.MaxCapacity} | Határidő: {item.Deadline:g} | {(item.Active ? "Aktív" : "Inaktív")}");
        }
    }

    private string ReadRequiredText(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string value = ReadInput();
            if (!string.IsNullOrWhiteSpace(value))
                return value;

            ShowMessage("A mező nem lehet üres.");
        }
    }

    private int ReadInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(ReadInput(), out int value))
                return value;

            ShowMessage("Érvényes egész számot adj meg.");
        }
    }

    private DateTime ReadDateTime(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string trimmed = ReadInput();
            if (DateTime.TryParse(trimmed, CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime value) ||
                DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
                return value;

            ShowMessage("Érvényes dátumot/időpontot adj meg (pl. 2026-12-20 18:00).");
        }
    }

    private static void SafeClear()
    {
        if (!Console.IsOutputRedirected)
            Console.Clear();
    }
}
