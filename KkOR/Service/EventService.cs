using KkOR.Data;
using KkOR.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KkOR.Service
{
    public class EventService
    {
        private readonly DataStorage data;

        public EventService(DataStorage data)
        {
            this.data = data;
        }

        public Event[] GetAllEvents() => data.Events.Values.ToArray();
        public Event? GetEventDetails(string eventId) => data.GetEventById(eventId);

        public Event[] SearchEvents(string query)
        {
            query = query.Trim();
            return data.Events.Values.Where(item =>
                item.EventId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.ClubId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.BookId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Location.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        public void AddEvent(string clubId, string bookId, string title, DateTime dateTime,
            string location, int maxCapacity, DateTime deadline) => throw new NotImplementedException();
        public void UpdateEvent(string eventId, string clubId, string bookId, string title,
            DateTime dateTime, string location, int maxCapacity, DateTime deadline) =>
            throw new NotImplementedException();
        public void DeactivateEvent(string eventId) => throw new NotImplementedException();
    }
}
