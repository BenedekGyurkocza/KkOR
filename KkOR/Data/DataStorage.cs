using KkOR.Model;
namespace KkOR.Data;

public class DataStorage
{
    public Map<Category> Categories { get; } = new(MapType.CategoryMap);
    public Map<Book> Books { get; } = new(MapType.BookMap);
    public Map<Member> Members { get; } = new(MapType.MemberMap);
    public Map<Club> Clubs { get; } = new(MapType.ClubMap);
    public Map<Event> Events { get; } = new(MapType.EventMap);
    public Map<Registration> Registrations { get; } = new(MapType.RegistrationMap);
    public Map<Review> Reviews { get; } = new(MapType.ReviewMap);

    public Category? GetCategoryById(string id) => Categories.GetValueOrDefault(id);
    public Book? GetBookById(string id) => Books.GetValueOrDefault(id);
    public Member? GetMemberById(string id) => Members.GetValueOrDefault(id);
    public Club? GetClubById(string id) => Clubs.GetValueOrDefault(id);
    public Event? GetEventById(string id) => Events.GetValueOrDefault(id);
    public Registration? GetRegistrationById(string id) => Registrations.GetValueOrDefault(id);
    public Review? GetReviewById(string id) => Reviews.GetValueOrDefault(id);
}
