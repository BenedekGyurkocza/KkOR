using KkOR.Data;
using KkOR.Session;

namespace KkOR.Service;

public sealed class ServiceRegistry
{
    public ServiceRegistry(DataStorage data, AuthorizationService? auth = null)
    {
        Books = new BookService(data, auth);
        Clubs = new ClubService(data, auth);
        Events = new EventService(data, auth);
        Reviews = new ReviewService(data, auth);
        Registrations = new RegistrationService(data, auth);
        Statistics = new StatisticsService(data, auth);
    }

    public BookService Books { get; }
    public ClubService Clubs { get; }
    public EventService Events { get; }
    public ReviewService Reviews { get; }
    public RegistrationService Registrations { get; }
    public StatisticsService Statistics { get; }
}
