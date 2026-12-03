using KkOR.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace KkOR.Data
{
    internal class JsonData
    {
        public JsonData() { }
        public required List<Category> Categories { get; set; }
        public required List<Book> Books { get; set; }
        public required List<Member> Members { get; set; }
        public required List<Club> Clubs { get; set; }
        public required List<Event> Events { get; set; }
        public required List<Registration> Registrations { get; set; }
        public required List<Review> Reviews { get; set; }
    }
}
