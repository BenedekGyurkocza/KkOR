using System;
using System.Collections.Generic;
using System.Text;

namespace KkOR.Model
{
    public class Book
    {
        public string BookId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Author { get; set; } = "";
        public string Isbn { get; set; } = "";
        public int PublishedYear { get; set; }
        public string CategoryId { get; set; } = "";
        public bool Active { get; set; }

        public Review[] GetReviews() => throw new NotImplementedException();
        public bool Validate() => throw new NotImplementedException();
        public void UpdateDetails(string title, string author, string isbn,
            int publishedYear, Category category) => throw new NotImplementedException();
        public void Deactivate() => throw new NotImplementedException();
    }
}
