using System.Text.Json;
using System.Text.Json.Serialization;
using KkOR.Model;
namespace KkOR.Data;

public class DataLoader
{
    public DataStorage Load(string filePath)
    {
        return LoadFrom(File.ReadAllText(filePath));
    }

    public DataStorage LoadFrom(string json)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));

        JsonData data = JsonSerializer.Deserialize<JsonData>(json, options)
            ?? throw new JsonException("A JSON fájl rosszul formázott vagy korrupt.");

        // A betöltött adatok alapvető ellenőrzése.
        DataValidator.Validate(data);

        var storage = new DataStorage();

        foreach (var category in data.Categories)
            storage.Categories.Add(category.CategoryId, category);

        foreach (var book in data.Books)
            storage.Books.Add(book.BookId, book);

        foreach (var elem in data.Members)
        {
            Member member = elem.Role == "club_leader" ? new ClubLeader
            {
                MemberId = elem.MemberId,
                Name = elem.Name,
                Email = elem.Email,
                Role = elem.Role
            } : elem;

            storage.Members.Add(member.MemberId, member);
        }

        foreach (var club in data.Clubs)
            storage.Clubs.Add(club.ClubId, club);

        foreach (var item in data.Events)
            storage.Events.Add(item.EventId, item);

        foreach (var registration in data.Registrations)
            storage.Registrations.Add(registration.RegistrationId, registration);

        foreach (var review in data.Reviews)
            storage.Reviews.Add(review.ReviewId, review);

        return storage;
    }
}
