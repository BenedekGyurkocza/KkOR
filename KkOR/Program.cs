using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KkOR.Data;
using KkOR.Model;
using KkOR.Service;
using KkOR.Session;
using KkOR.UI;

namespace KkOR;

public class Program
{
    private sealed class ExitRequestedException : Exception { }

    private static string[] _args = Array.Empty<string>();
    private static DataStorage? _data;
    private static ServiceRegistry? _services;
    private static SessionManager? _sessionManager;
    private static AuthorizationService? _auth;
    private static ConsoleUI? _ui;

    public static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        _args = args;

        try
        {
            _data = Initialize();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or JsonException or ArgumentException or NullReferenceException)
        {
            Console.Error.WriteLine($"Adatbetöltési hiba: {ex.Message}");
            Environment.ExitCode = 1;
            return;
        }

        _sessionManager = new SessionManager(_data);
        _auth = new AuthorizationService(_sessionManager);
        _services = new ServiceRegistry(_data, _auth);
        _ui = new ConsoleUI(_data, _services, _sessionManager, _auth);

        try
        {
            while (true)
            {
                UserRole role = SelectRole();

                if (role is UserRole.Member or UserRole.Leader)
                {
                    string memberId = SelectMember(role);
                    if (string.IsNullOrEmpty(memberId))
                        continue;

                    _sessionManager.StartSession(role, memberId);
                }
                else
                {
                    _sessionManager.StartSession(UserRole.Admin);
                }

                if (!Console.IsOutputRedirected)
                    Console.Clear();

                RunSession();

                if (_ui.ExitRequested)
                    break;
            }
        }
        catch (ExitRequestedException)
        {
        }
    }

    public static DataStorage Initialize()
    {
        string filePath = _args.Length > 0 ? _args[0] :
            Path.Combine(AppContext.BaseDirectory, "konyvklub.json");

        return new DataLoader().Load(filePath);
    }

    public static UserRole SelectRole()
    {
        DataStorage data = _data ?? throw new InvalidOperationException("Az adatok még nincsenek betöltve.");

        while (true)
        {
            Console.WriteLine("=== Könyvklub és Olvasókör ===");
            Console.WriteLine(
                $"Betöltve: {data.Books.Count} könyv, {data.Categories.Count} kategória, " +
                $"{data.Members.Count} tag, {data.Clubs.Count} klub, {data.Events.Count} esemény, " +
                $"{data.Registrations.Count} jelentkezés, {data.Reviews.Count} értékelés.");
            Console.WriteLine();
            Console.WriteLine("Szerepkör kiválasztása:");
            Console.WriteLine("1 - Tag");
            Console.WriteLine("2 - Klubvezető");
            Console.WriteLine("3 - Adminisztrátor");
            Console.WriteLine("0 - Kilépés");
            Console.Write("Választás: ");

            string? input = Console.ReadLine()?.Trim();
            if (input is null or "0")
                throw new ExitRequestedException();

            switch (input)
            {
                case "1":
                    return UserRole.Member;
                case "2":
                    return UserRole.Leader;
                case "3":
                    return UserRole.Admin;
                default:
                    Console.WriteLine("Érvénytelen választás. Próbáld újra.\n");
                    break;
            }
        }
    }

    public static string SelectMember(UserRole role)
    {
        SessionManager sessionManager = _sessionManager ?? throw new InvalidOperationException("A SessionManager nincs inicializálva.");

        Member[] users = sessionManager.GetSelectableUsers(role);
        if (users.Length == 0)
        {
            Console.WriteLine("Nincs választható felhasználó ebben a szerepkörben.\n");
            return string.Empty;
        }

        string title = role == UserRole.Leader ? "Klubvezető" : "Tag";
        while (true)
        {
            Console.WriteLine($"\n{title} kiválasztása:");
            for (int i = 0; i < users.Length; i++)
            {
                Console.WriteLine($"{i + 1} - [{users[i].MemberId}] {users[i].Name} ({users[i].Email})");
            }
            Console.WriteLine("0 - Vissza a szerepkörválasztáshoz");
            Console.Write("Választás (sorszám vagy ID): ");

            string? input = Console.ReadLine()?.Trim();
            if (input is null)
                throw new ExitRequestedException();

            if (input == "0")
            {
                Console.WriteLine();
                return string.Empty;
            }

            Member? chosen = null;
            if (int.TryParse(input, out int index) && index >= 1 && index <= users.Length)
            {
                chosen = users[index - 1];
            }
            else
            {
                chosen = users.FirstOrDefault(u =>
                    string.Equals(u.MemberId, input, StringComparison.OrdinalIgnoreCase));
            }

            if (chosen is not null)
                return chosen.MemberId;

            Console.WriteLine("Érvénytelen felhasználó-választás.");
        }
    }

    public static void RunSession()
    {
        SessionManager sessionManager = _sessionManager ?? throw new InvalidOperationException("A SessionManager nincs inicializálva.");
        ConsoleUI ui = _ui ?? throw new InvalidOperationException("A ConsoleUI nincs inicializálva.");

        UserRole? role = sessionManager.GetCurrentRole();
        if (role is null)
            return;

        ui.ShowMainMenu(role.Value);
    }
}
