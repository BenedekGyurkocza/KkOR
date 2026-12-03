using KkOR.Data;

namespace KkOR.Service;

public sealed class ServiceRegistry
{
    public ServiceRegistry(DataStorage data)
    {
        Books = new BookService(data);
        Clubs = new ClubService(data);
        Events = new EventService(data);
        Reviews = new ReviewService(data);
    }

    public BookService Books { get; }
    public ClubService Clubs { get; }
    public EventService Events { get; }
    public ReviewService Reviews { get; }
}
